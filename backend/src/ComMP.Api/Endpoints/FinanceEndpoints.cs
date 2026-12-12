using System.Net;
using System.Text;
using ComMP.Application.Finance;

namespace ComMP.Api.Endpoints;

public sealed record SimulatorRefundRequest(decimal Amount);

internal static class FinanceEndpoints
{
    public const string SignatureHeader = "X-Commp-Signature";

    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var f = app.MapGroup("/api/finance").WithTags("Finance").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        f.MapGet("/purposes", async (FinanceService s, CancellationToken ct) => TypedResults.Ok(await s.PurposesAsync(ct).ConfigureAwait(false)))
            .WithName("ListFinancialPurposes").WithSummary("Purposes with their financial account and legal recipient (FIN-06/07).");
        f.MapGet("/plans", async (FinanceService s, CancellationToken ct) => TypedResults.Ok(await s.PlansAsync(ct).ConfigureAwait(false)))
            .WithName("ListDuesPlans");
        f.MapPost("/plans", async (SaveDuesPlanRequest body, FinanceService s, CancellationToken ct) => TypedResults.Ok(await s.CreatePlanAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreateDuesPlan");
        f.MapGet("/obligations", async (Guid? personId, string? status, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.ObligationsAsync(personId, status, ct).ConfigureAwait(false)))
            .WithName("ListObligations").WithSummary("Obligations in the caller's Finance.Read scope; status is derived from allocations.");
        f.MapPost("/obligations", async (CreateObligationRequest body, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.CreateObligationAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreateObligation");
        f.MapPost("/obligations/{obligationId:guid}/exempt", async (Guid obligationId, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.ExemptAsync(obligationId, ct).ConfigureAwait(false)))
            .WithName("ExemptObligation").ProducesProblem(StatusCodes.Status409Conflict);
        f.MapPost("/payments/manual", async (ManualPaymentRequest body, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RecordManualPaymentAsync(body, ct).ConfigureAwait(false)))
            .WithName("RecordManualPayment").WithSummary("Record cash, POS or bank transfer. Online payments arrive only by webhook.");
        f.MapGet("/transactions", async (Guid? personId, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.TransactionsAsync(personId, ct).ConfigureAwait(false)))
            .WithName("ListTransactions");
        f.MapPost("/transactions/{transactionId:guid}/refund", async (Guid transactionId, RefundRequest body, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RefundManualAsync(transactionId, body, ct).ConfigureAwait(false)))
            .WithName("RefundManualPayment");
        f.MapGet("/summary", async (FinanceService s, CancellationToken ct) => TypedResults.Ok(await s.SummaryAsync(ct).ConfigureAwait(false)))
            .WithName("GetFinanceSummary").WithSummary("Expected, paid, outstanding and overdue per purpose and currency.");
        f.MapGet("/export/obligations.csv", async (FinanceService s, CancellationToken ct) =>
                TypedResults.Text(await s.ExportCsvAsync(ct).ConfigureAwait(false), "text/csv", Encoding.UTF8))
            .WithName("ExportObligations").WithSummary("CSV export of obligations in scope. Audited.");
        f.MapGet("/webhook-deliveries", async (FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.WebhookDeliveriesAsync(ct).ConfigureAwait(false)))
            .WithName("ListWebhookDeliveries");

        // DEMO ONLY simulator controls for staff (D-09): refund through the "provider", replay a delivery.
        f.MapPost("/simulator/attempts/{attemptId:guid}/refund",
                async (Guid attemptId, SimulatorRefundRequest body, FinanceService s, SimulatorDriver sim, CancellationToken ct) =>
                {
                    await s.RequireManageForAttemptAsync(attemptId, ct).ConfigureAwait(false);
                    return TypedResults.Ok(await sim.RefundAsync(attemptId, body.Amount, ct).ConfigureAwait(false));
                })
            .WithName("SimulatorRefund").WithSummary("DEMO ONLY: the simulator sends a signed refund webhook.");
        f.MapPost("/simulator/webhook-deliveries/{deliveryId:guid}/replay",
                async (Guid deliveryId, FinanceService s, SimulatorDriver sim, CancellationToken ct) =>
                {
                    await s.RequireManageAnywhereAsync(ct).ConfigureAwait(false);
                    return TypedResults.Ok(await sim.ReplayAsync(deliveryId, ct).ConfigureAwait(false));
                })
            .WithName("SimulatorReplayWebhook").WithSummary("DEMO ONLY: redeliver a stored webhook; it must be recorded as a duplicate.");

        var me = app.MapGroup("/api/me").WithTags("Me").RequireAuthorization();
        me.MapGet("/obligations", async (FinanceService s, CancellationToken ct) => TypedResults.Ok(await s.MineAsync(ct).ConfigureAwait(false)))
            .WithName("ListMyObligations").WithSummary("My dues and fees with their status.");
        me.MapPost("/obligations/{obligationId:guid}/checkout", async (Guid obligationId, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.CheckoutAsync(obligationId, ct).ConfigureAwait(false)))
            .WithName("StartCheckout").WithSummary("Start a hosted checkout. Nothing is paid until the provider's webhook confirms it.")
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        me.MapGet("/payment-attempts/{attemptId:guid}", async (Guid attemptId, FinanceService s, CancellationToken ct) =>
                TypedResults.Ok(await s.MyAttemptAsync(attemptId, ct).ConfigureAwait(false)))
            .WithName("GetMyPaymentAttempt").WithSummary("Poll after returning from checkout; the status changes only by webhook.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Provider webhooks: anonymous, verified by signature over the raw body.
        app.MapPost("/api/payments/webhooks/{provider}", async (string provider, HttpRequest request, PaymentWebhookProcessor p, CancellationToken ct) =>
            {
                using var reader = new StreamReader(request.Body, Encoding.UTF8);
                var body = await reader.ReadToEndAsync(ct).ConfigureAwait(false);
                return TypedResults.Ok(await p.ProcessAsync(provider, body, request.Headers[SignatureHeader].ToString(), ct).ConfigureAwait(false));
            })
            .WithTags("Payments").WithName("ReceivePaymentWebhook").Accepts<string>("application/json")
            .WithSummary("Signed provider webhook. Invalid signature → 401; duplicates are acknowledged and ignored.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // DEMO ONLY hosted checkout page (D-09). Never shown in Production: the simulator cannot start there.
        var sim = app.MapGroup("/api/payments/simulator").WithTags("Payments").ExcludeFromDescription();
        sim.MapGet("/checkout/{attemptId:guid}", async (Guid attemptId, SimulatorDriver d, CancellationToken ct) =>
        {
            var a = await d.AttemptAsync(attemptId, ct).ConfigureAwait(false);
            var amount = WebUtility.HtmlEncode($"{a.Amount:0.00} {a.Currency}");
            var buttons = a.Status == Domain.Finance.AttemptStatus.Created
                ? $"""
                  <form method="post" action="{attemptId}/pay"><button class="pay">Pay {amount} (simulated)</button></form>
                  <form method="post" action="{attemptId}/fail"><button>Simulate a declined card</button></form>
                  <form method="post" action="{attemptId}/cancel"><button>Cancel</button></form>
                  """
                : $"<p>This checkout is already <b>{a.Status}</b>.</p>";
            return Results.Content(Page("Checkout", $"<p>Amount: <b>{amount}</b></p>{buttons}"), "text/html; charset=utf-8");
        });
        sim.MapPost("/checkout/{attemptId:guid}/{outcome}", async (Guid attemptId, string outcome, SimulatorDriver d, CancellationToken ct) =>
        {
            var result = await d.CompleteCheckoutAsync(attemptId, outcome, ct).ConfigureAwait(false);
            return Results.Content(Page("Done",
                $"<p>The simulator sent a signed <code>{WebUtility.HtmlEncode(outcome)}</code> webhook (result: <code>{WebUtility.HtmlEncode(result.Outcome)}</code>).</p>"
                + "<p>You can close this page and return to the app.</p>"), "text/html; charset=utf-8");
        }).DisableAntiforgery();

        return app;
    }

    private static string Page(string title, string body) => $$"""
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
        <title>DEMO ONLY · {{title}}</title>
        <style>body{font-family:system-ui,sans-serif;max-width:28rem;margin:2rem auto;padding:0 1rem}
        .demo{background:#b00020;color:#fff;padding:.6rem;border-radius:6px;font-weight:700;text-align:center}
        button{display:block;width:100%;margin:.5rem 0;padding:.7rem;font-size:1rem;border-radius:6px;border:1px solid #555;background:#fff}
        button.pay{background:#1b5e20;color:#fff;border:none}</style></head>
        <body><p class="demo">DEMO ONLY · simulated payment · no real money · no card data</p><h1>{{title}}</h1>{{body}}</body></html>
        """;
}
