using ComMP.Api.Auth;
using ComMP.Application.IdentityAccess;
using ComMP.Domain.People;
using ComMP.Infrastructure.IdentityAccess;

namespace ComMP.Api.Endpoints;

public sealed record OtpRequest(string Contact);

public sealed record OtpVerifyRequest(string Contact, string Code, string Client);

public sealed record RefreshRequest(string? RefreshToken, string Client);

/// <summary>
/// Tokens after sign-in. For mobile the refresh token is in the body (keep it in expo-secure-store).
/// For web it is null here and set as an httpOnly cookie instead.
/// </summary>
public sealed record TokenResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string? RefreshToken, DateTimeOffset RefreshTokenExpiresAt);

public sealed record DevOtpResponse(string Contact, string Code, DateTimeOffset SentAt);

public sealed record DemoInboxResponse(IReadOnlyList<DemoInboxEntry> Codes);

internal static class DemoEnvironment
{
    public const string Name = "Demo";
}

internal static class AuthEndpoints
{
    public const string RefreshCookie = "commp_rt";

    /// <summary>Browsers must send this header on cookie-based refresh/logout; it forces a CORS preflight (CSRF guard).</summary>
    public const string ClientHeader = "X-Commp-Client";

    /// <summary>Shared key for the hosted demo inbox (D-36).</summary>
    public const string DemoKeyHeader = "X-Demo-Key";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app, bool isDevelopment, bool isDemo = false)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth").RequireRateLimiting(AuthenticationSetup.AuthRateLimit);

        group.MapPost("/otp/request", async (OtpRequest body, AuthService auth, CancellationToken ct) =>
            {
                await auth.RequestCodeAsync(body.Contact, ct).ConfigureAwait(false);
                return TypedResults.Accepted((string?)null);
            })
            .WithName("RequestOtp")
            .WithSummary("Send a sign-in code. Always 202, whether or not an account exists.");

        group.MapPost("/otp/verify", async (OtpVerifyRequest body, AuthService auth, HttpContext http, CancellationToken ct) =>
            {
                var client = ParseClient(body.Client);
                var result = await auth.VerifyCodeAsync(body.Contact, body.Code, client, ct).ConfigureAwait(false);
                return TypedResults.Ok(Respond(result, client, http));
            })
            .WithName("VerifyOtp")
            .WithSummary("Exchange a sign-in code for tokens.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", async (RefreshRequest body, AuthService auth, HttpContext http, CancellationToken ct) =>
            {
                var client = ParseClient(body.Client);
                var token = ReadRefreshToken(body.RefreshToken, client, http);
                var result = await auth.RefreshAsync(token, client, ct).ConfigureAwait(false);
                return TypedResults.Ok(Respond(result, client, http));
            })
            .WithName("RefreshToken")
            .WithSummary("Rotate the refresh token and get a new access token. Reusing an old refresh token revokes the session.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", async (RefreshRequest body, AuthService auth, HttpContext http, CancellationToken ct) =>
            {
                var client = ParseClient(body.Client);
                string? token = null;
                try
                {
                    token = ReadRefreshToken(body.RefreshToken, client, http);
                }
                catch (Application.Common.AuthenticationFailedException)
                {
                    // Signing out without a session is fine.
                }

                await auth.SignOutAsync(token, ct).ConfigureAwait(false);
                http.Response.Cookies.Delete(RefreshCookie, CookieOptions(http, DateTimeOffset.UnixEpoch));
                return TypedResults.NoContent();
            })
            .WithName("Logout")
            .WithSummary("Revoke the session's refresh tokens.");

        if (isDevelopment)
        {
            // D-06: exists only in Development; there is no switch to enable it elsewhere.
            app.MapGet("/api/dev/otp", (string contact, DevelopmentOtpSender sender) =>
                {
                    var normalized = ContactPoint.Parse(contact).Value;
                    return sender.Latest(normalized) is { } entry
                        ? Results.Ok(new DevOtpResponse(normalized, entry.Code, entry.SentAt))
                        : Results.NotFound();
                })
                .WithTags("Development")
                .WithName("GetDevOtp")
                .WithSummary("Development only: latest sign-in code sent to a contact.")
                .ExcludeFromDescription();
        }

        if (isDemo)
        {
            // D-36: exists only in the hosted Demo environment; the key comes from the server's env file.
            app.MapGet("/api/demo/inbox", (HttpContext http, DemoInboxOtpSender inbox,
                    Microsoft.Extensions.Options.IOptions<DemoInboxOptions> options, ISecretHasher hasher) =>
                {
                    var key = http.Request.Headers[DemoKeyHeader].ToString();
                    return key.Length > 0 && hasher.FixedTimeEquals(key, options.Value.Key)
                        ? Results.Ok(new DemoInboxResponse(inbox.Recent()))
                        : Results.Unauthorized();
                })
                .RequireRateLimiting(AuthenticationSetup.AuthRateLimit)
                .WithTags("Demo")
                .WithName("GetDemoInbox")
                .ExcludeFromDescription();
        }

        return app;
    }

    private static ClientKind ParseClient(string? client) => client?.ToLowerInvariant() switch
    {
        "web" => ClientKind.Web,
        "mobile" => ClientKind.Mobile,
        _ => throw new Domain.Common.DomainException("validation", "client must be 'web' or 'mobile'."),
    };

    private static string ReadRefreshToken(string? fromBody, ClientKind client, HttpContext http)
    {
        if (client == ClientKind.Mobile)
        {
            return string.IsNullOrEmpty(fromBody) ? throw new Application.Common.AuthenticationFailedException() : fromBody;
        }

        if (!string.Equals(http.Request.Headers[ClientHeader], "web", StringComparison.Ordinal)
            || !http.Request.Cookies.TryGetValue(RefreshCookie, out var cookie) || string.IsNullOrEmpty(cookie))
        {
            throw new Application.Common.AuthenticationFailedException();
        }

        return cookie;
    }

    private static TokenResponse Respond(SignInResult result, ClientKind client, HttpContext http)
    {
        if (client == ClientKind.Mobile)
        {
            return new TokenResponse(result.AccessToken, result.AccessTokenExpiresAt, result.RefreshToken, result.RefreshTokenExpiresAt);
        }

        http.Response.Cookies.Append(RefreshCookie, result.RefreshToken, CookieOptions(http, result.RefreshTokenExpiresAt));
        return new TokenResponse(result.AccessToken, result.AccessTokenExpiresAt, null, result.RefreshTokenExpiresAt);
    }

    private static CookieOptions CookieOptions(HttpContext http, DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expires,
        IsEssential = true,
    };
}
