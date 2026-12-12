using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ComMP.Application.Finance;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.Payments;

/// <summary>
/// DEMO ONLY payment provider (D-09): hosted checkout page served by this API and HMAC-SHA256 signed
/// webhooks in the format <c>t=&lt;unix seconds&gt;,v1=&lt;hex hmac of "t.body"&gt;</c>. It cannot be
/// enabled in Production (checked at startup).
/// </summary>
public sealed class SimulatedPaymentProvider(IOptions<PaymentOptions> options) : IPaymentProvider, ISimulatorSigner
{
    public string Name => SimulatorDriver.ProviderName;

    public bool IsDemo => true;

    public Uri CheckoutUrl(Guid attemptId) =>
        new($"{options.Value.PublicBaseUrl.TrimEnd('/')}/api/payments/simulator/checkout/{attemptId}");

    public string Sign(string body, DateTimeOffset nowUtc)
    {
        var t = nowUtc.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return $"t={t},v1={Hmac($"{t}.{body}")}";
    }

    public ProviderWebhookEvent? VerifyAndParse(string rawBody, string? signatureHeader, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrEmpty(signatureHeader))
        {
            return null;
        }

        var parts = signatureHeader.Split(',').Select(p => p.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1], StringComparer.Ordinal);
        if (!parts.TryGetValue("t", out var t) || !parts.TryGetValue("v1", out var v1)
            || !long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var unix))
        {
            return null;
        }

        var age = nowUtc - DateTimeOffset.FromUnixTimeSeconds(unix);
        if (age.Duration() > TimeSpan.FromSeconds(options.Value.SignatureToleranceSeconds))
        {
            return null;
        }

        byte[] expected = Encoding.ASCII.GetBytes(Hmac($"{t}.{rawBody}"));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(v1)))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            var r = doc.RootElement;
            return new ProviderWebhookEvent(
                r.GetProperty("id").GetString()!,
                r.GetProperty("type").GetString()!,
                r.GetProperty("attemptId").GetGuid(),
                r.TryGetProperty("providerTransactionId", out var tx) && tx.ValueKind == JsonValueKind.String ? tx.GetString() : null,
                decimal.Parse(r.GetProperty("amount").GetString()!, NumberStyles.Number, CultureInfo.InvariantCulture),
                r.GetProperty("currency").GetString()!,
                r.GetProperty("occurredAt").GetDateTimeOffset(),
                r.TryGetProperty("failureReason", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    private string Hmac(string data) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.SimulatorWebhookSecret), Encoding.UTF8.GetBytes(data)));
}
