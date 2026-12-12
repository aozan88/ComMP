using System.Security.Claims;
using ComMP.Application.Common;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ComMP.Api.Auth;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserAccountId => Read(JwtRegisteredClaimNames.Sub);

    public Guid? PersonId => Read("pid");

    public string? CorrelationId => accessor.HttpContext?.TraceIdentifier;

    private Guid? Read(string type) =>
        IsAuthenticated && Guid.TryParse(Principal!.FindFirst(type)?.Value, out var id) ? id : null;
}
