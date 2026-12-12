using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ComMP.Api.Endpoints;
using ComMP.Application.Finance;
using ComMP.Application.People;
using Microsoft.Extensions.DependencyInjection;

namespace ComMP.IntegrationTests;

/// <summary>
/// Slice E gate (ROADMAP Milestone 4): a simulated payment updates one obligation once; duplicate,
/// replayed, forged or stale webhooks change nothing; manual payments, partial allocation, failure,
/// cancellation and refunds; finance permissions with allowed and denied cases.
/// </summary>
public sealed class FinanceTests(AfApi api) : IClassFixture<AfApi>
{
    private const string Ayse = "ayse@af.example.test";      // Member: pays her own dues
    private const string Zeynep = "zeynep@af.example.test";
    private const string Can = "can@af.example.test";        // Finance (organization)
    private const string Deniz = "deniz@af.example.test";    // Owner: Finance.Read only
    private const string Mehmet = "mehmet@af.example.test";  // BranchAdmin: no finance
    private const string Sysadmin = "sysadmin@af.example.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<ObligationDto> NewObligationAsync(HttpClient finance, decimal amount = 300m, string person = "ayse")
    {
        var response = await finance.PostAsJsonAsync("/api/finance/obligations", new CreateObligationRequest(
            api.SeedId("person", person), api.SeedId("purpose", "aidat"), null, "Test aidatı", amount, "TRY", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3)), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var o = (await response.Content.ReadFromJsonAsync<ObligationDto>(Ct))!;
        api.TrackObligation(o.Id);
        return o;
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static async Task<ObligationDto> MineAsync(HttpClient member, Guid obligationId) =>
        (await member.GetFromJsonAsync<List<ObligationDto>>("/api/me/obligations", Ct))!.Single(o => o.Id == obligationId);

    private async Task<string> SimulateAsync(Guid attemptId, string outcome)
    {
        using var browser = api.Anonymous();
        var r = await browser.PostAsync($"/api/payments/simulator/checkout/{attemptId}/{outcome}", null, Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadAsStringAsync(Ct);
    }

    private (string Body, string Signature) Signed(object payload, DateTimeOffset? at = null)
    {
        var body = JsonSerializer.Serialize(payload, WebJson);
        var signer = api.Factory.Services.GetRequiredService<ISimulatorSigner>();
        return (body, signer.Sign(body, at ?? DateTimeOffset.UtcNow));
    }

    private async Task<HttpResponseMessage> PostWebhookAsync(string body, string? signature, string provider = "simulated")
    {
        using var client = api.Anonymous();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        if (signature is not null)
        {
            content.Headers.Add(FinanceEndpoints.SignatureHeader, signature);
        }

        return await client.PostAsync($"/api/payments/webhooks/{provider}", content, Ct);
    }

    [Fact]
    public async Task Simulated_payment_is_confirmed_only_by_the_webhook_and_only_once()
    {
        using var can = await api.SignInAsync(Can);
        using var ayse = await api.SignInAsync(Ayse);
        var o = await NewObligationAsync(can);

        var checkout = (await (await ayse.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).Content.ReadFromJsonAsync<CheckoutDto>(Ct))!;
        Assert.True(checkout.IsDemo);
        Assert.Equal(300m, checkout.Amount);
        // Opening the checkout page or returning to the app changes nothing.
        using (var browser = api.Anonymous())
        {
            Assert.Contains("DEMO ONLY", await browser.GetStringAsync(checkout.CheckoutUrl.PathAndQuery, Ct), StringComparison.Ordinal);
        }

        Assert.Equal("Expected", (await MineAsync(ayse, o.Id)).Status);
        Assert.Equal("Created", (await ayse.GetFromJsonAsync<PaymentAttemptDto>($"/api/me/payment-attempts/{checkout.AttemptId}", Ct))!.Status);

        Assert.Contains("processed", await SimulateAsync(checkout.AttemptId, "pay"), StringComparison.Ordinal);
        var paid = await MineAsync(ayse, o.Id);
        Assert.Equal("Paid", paid.Status);
        Assert.Equal(300m, paid.PaidAmount);
        Assert.Equal("Succeeded", (await ayse.GetFromJsonAsync<PaymentAttemptDto>($"/api/me/payment-attempts/{checkout.AttemptId}", Ct))!.Status);

        // A second "pay" on the same checkout and a replay of the stored webhook are both no-ops.
        Assert.Contains("attempt_already_completed", await SimulateAsync(checkout.AttemptId, "pay"), StringComparison.Ordinal);
        var deliveries = (await can.GetFromJsonAsync<List<WebhookDeliveryDto>>("/api/finance/webhook-deliveries", Ct))!;
        var delivery = deliveries.First(d => d.Outcome == "processed" && d.EventType == WebhookEventTypes.PaymentSucceeded);
        var replay = (await (await can.PostAsync($"/api/finance/simulator/webhook-deliveries/{delivery.Id}/replay", null, Ct))
            .Content.ReadFromJsonAsync<WebhookResult>(Ct))!;
        Assert.Equal("duplicate", replay.Outcome);

        var transactions = (await can.GetFromJsonAsync<List<TransactionDto>>($"/api/finance/transactions?personId={api.SeedId("person", "ayse")}", Ct))!;
        Assert.Single(transactions, t => t.ObligationIds.Contains(o.Id));
        Assert.Equal(300m, (await MineAsync(ayse, o.Id)).PaidAmount);
    }

    [Fact]
    public async Task Forged_stale_or_tampered_webhooks_are_rejected_and_amount_mismatch_changes_nothing()
    {
        using var can = await api.SignInAsync(Can);
        using var ayse = await api.SignInAsync(Ayse);
        var o = await NewObligationAsync(can, 120m);
        var checkout = (await (await ayse.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).Content.ReadFromJsonAsync<CheckoutDto>(Ct))!;
        object Event(string id, string amount) => new
        {
            id, type = WebhookEventTypes.PaymentSucceeded, attemptId = checkout.AttemptId, providerTransactionId = $"forged_{id}",
            amount, currency = "TRY", occurredAt = DateTimeOffset.UtcNow,
        };

        var (body, signature) = Signed(Event("evt_forged", "120"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostWebhookAsync(body, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostWebhookAsync(body, "t=1,v1=deadbeef")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostWebhookAsync(body.Replace("120", "1", StringComparison.Ordinal), signature)).StatusCode);
        var (staleBody, staleSignature) = Signed(Event("evt_stale", "120"), DateTimeOffset.UtcNow.AddHours(-1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostWebhookAsync(staleBody, staleSignature)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostWebhookAsync(body, signature, "unknown")).StatusCode);

        var (mismatch, mismatchSig) = Signed(Event($"evt_{Guid.NewGuid():N}", "1"));
        var result = (await (await PostWebhookAsync(mismatch, mismatchSig)).Content.ReadFromJsonAsync<WebhookResult>(Ct))!;
        Assert.Equal("amount_mismatch", result.Outcome);
        Assert.Equal("Expected", (await MineAsync(ayse, o.Id)).Status);

        // A valid delivery posted twice is applied once.
        var (good, goodSig) = Signed(Event($"evt_{Guid.NewGuid():N}", "120"));
        Assert.Equal("processed", (await (await PostWebhookAsync(good, goodSig)).Content.ReadFromJsonAsync<WebhookResult>(Ct))!.Outcome);
        Assert.Equal("duplicate", (await (await PostWebhookAsync(good, goodSig)).Content.ReadFromJsonAsync<WebhookResult>(Ct))!.Outcome);
        Assert.Equal(120m, (await MineAsync(ayse, o.Id)).PaidAmount);
    }

    [Fact]
    public async Task Failed_and_cancelled_checkouts_leave_the_obligation_open()
    {
        using var can = await api.SignInAsync(Can);
        using var ayse = await api.SignInAsync(Ayse);
        var o = await NewObligationAsync(can);

        foreach (var (outcome, status) in new[] { ("fail", "Failed"), ("cancel", "Cancelled") })
        {
            var checkout = (await (await ayse.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).Content.ReadFromJsonAsync<CheckoutDto>(Ct))!;
            await SimulateAsync(checkout.AttemptId, outcome);
            Assert.Equal(status, (await ayse.GetFromJsonAsync<PaymentAttemptDto>($"/api/me/payment-attempts/{checkout.AttemptId}", Ct))!.Status);
            Assert.Equal("Expected", (await MineAsync(ayse, o.Id)).Status);
        }
    }

    [Fact]
    public async Task Manual_payment_allocates_partially_and_online_checkout_takes_the_rest_then_refund()
    {
        using var can = await api.SignInAsync(Can);
        using var ayse = await api.SignInAsync(Ayse);
        var o = await NewObligationAsync(can);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var manual = await can.PostAsJsonAsync("/api/finance/payments/manual", new ManualPaymentRequest(o.Id, "Cash", 100m, "TRY", today, "MAKBUZ-1"), Ct);
        Assert.Equal(HttpStatusCode.OK, manual.StatusCode);
        Assert.Equal("PartiallyPaid", (await MineAsync(ayse, o.Id)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await can.PostAsJsonAsync("/api/finance/payments/manual",
            new ManualPaymentRequest(o.Id, "Pos", 500m, "TRY", today, null), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await can.PostAsJsonAsync("/api/finance/payments/manual",
            new ManualPaymentRequest(o.Id, "Online", 10m, "TRY", today, null), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await can.PostAsJsonAsync("/api/finance/payments/manual",
            new ManualPaymentRequest(o.Id, "Cash", 10m, "EUR", today, null), Ct)).StatusCode);

        var checkout = (await (await ayse.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).Content.ReadFromJsonAsync<CheckoutDto>(Ct))!;
        Assert.Equal(200m, checkout.Amount);
        await SimulateAsync(checkout.AttemptId, "pay");
        Assert.Equal("Paid", (await MineAsync(ayse, o.Id)).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await ayse.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).StatusCode);

        // Online refunds go through the provider; manual refunds are recorded directly.
        var refund = (await (await can.PostAsJsonAsync($"/api/finance/simulator/attempts/{checkout.AttemptId}/refund", new SimulatorRefundRequest(50m), Ct))
            .Content.ReadFromJsonAsync<WebhookResult>(Ct))!;
        Assert.Equal("processed", refund.Outcome);
        var afterRefund = await MineAsync(ayse, o.Id);
        Assert.Equal("PartiallyPaid", afterRefund.Status);
        Assert.Equal(250m, afterRefund.PaidAmount);
        var txs = (await can.GetFromJsonAsync<List<TransactionDto>>($"/api/finance/transactions?personId={api.SeedId("person", "ayse")}", Ct))!;
        var online = txs.Single(t => t.ObligationIds.Contains(o.Id) && t is { Kind: "Payment", Method: "Online" });
        var cash = txs.Single(t => t.ObligationIds.Contains(o.Id) && t is { Kind: "Payment", Method: "Cash" });
        Assert.Equal(HttpStatusCode.BadRequest, (await can.PostAsJsonAsync($"/api/finance/transactions/{online.Id}/refund", new RefundRequest(10m), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await can.PostAsJsonAsync($"/api/finance/transactions/{cash.Id}/refund", new RefundRequest(100m), Ct)).StatusCode);
        Assert.Equal(150m, (await MineAsync(ayse, o.Id)).PaidAmount);
    }

    [Fact]
    public async Task Finance_permissions_are_enforced()
    {
        using var can = await api.SignInAsync(Can);
        using var ayse = await api.SignInAsync(Ayse);
        using var zeynep = await api.SignInAsync(Zeynep);
        using var deniz = await api.SignInAsync(Deniz);
        using var mehmet = await api.SignInAsync(Mehmet);
        using var sysadmin = await api.SignInAsync(Sysadmin);
        var o = await NewObligationAsync(can);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var client in new[] { ayse, mehmet, sysadmin })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/finance/obligations", Ct)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await zeynep.PostAsync($"/api/me/obligations/{o.Id}/checkout", null, Ct)).StatusCode);
        Assert.DoesNotContain((await zeynep.GetFromJsonAsync<List<ObligationDto>>("/api/me/obligations", Ct))!, x => x.Id == o.Id);

        // Owner reads finance but cannot record payments.
        Assert.Contains((await deniz.GetFromJsonAsync<List<ObligationDto>>("/api/finance/obligations", Ct))!, x => x.Id == o.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await deniz.PostAsJsonAsync("/api/finance/payments/manual",
            new ManualPaymentRequest(o.Id, "Cash", 10m, "TRY", today, null), Ct)).StatusCode);
        var card = (await deniz.GetFromJsonAsync<PersonCardDto>($"/api/people/{api.SeedId("person", "zeynep")}", Ct))!;
        Assert.Contains(card.PaymentSummary!.Lines, l => l.OverdueObligations >= 1);
        var csv = await can.GetStringAsync("/api/finance/export/obligations.csv", Ct);
        Assert.StartsWith("person,purpose", csv, StringComparison.Ordinal);
        var summary = (await can.GetFromJsonAsync<List<FinanceSummaryRow>>("/api/finance/summary", Ct))!;
        Assert.All(summary, r => Assert.Equal(3, r.Currency.Length));
        Assert.Equal(string.Empty, string.Concat(summary.Select(r => r.Outstanding < 0 ? "x" : string.Empty)));
        _ = CultureInfo.InvariantCulture;
    }
}

public sealed class BudoxFinanceTests(BudoxApi api) : IClassFixture<BudoxApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seeded_fees_show_paid_overdue_and_pos_in_euro()
    {
        using var paul = await api.SignInAsync("paul@budox.example.test");
        using var mert = await api.SignInAsync("mert@budox.example.test");
        var all = (await paul.GetFromJsonAsync<List<ObligationDto>>("/api/finance/obligations", Ct))!;
        Assert.All(all, o => Assert.Equal("EUR", o.Currency));
        Assert.Contains(all, o => o.Status == "Overdue");
        Assert.Contains(all, o => o.Status == "Paid");
        var mine = (await mert.GetFromJsonAsync<List<ObligationDto>>("/api/me/obligations", Ct))!;
        Assert.Contains(mine, o => o.Description.StartsWith("Boxen", StringComparison.Ordinal) && o.Status == "Expected");
    }
}
