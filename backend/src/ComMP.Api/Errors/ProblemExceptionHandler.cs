using ComMP.Application.Common;
using ComMP.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ComMP.Api.Errors;

/// <summary>Maps application exceptions to RFC 9457 problem details. Unknown errors stay 500 without details.</summary>
internal sealed class ProblemExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public static bool IsExpected(Exception exception) =>
        exception is AuthenticationFailedException or ForbiddenException or NotFoundException or DomainException;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, code) = exception switch
        {
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Authentication failed.", "unauthenticated"),
            ForbiddenException f => (StatusCodes.Status403Forbidden, f.Message, "forbidden"),
            NotFoundException n => (StatusCodes.Status404NotFound, n.Message, "not_found"),
            DomainException d when d.Code == "conflict" => (StatusCodes.Status409Conflict, d.Message, d.Code),
            DomainException d when d.Code == "not_eligible" => (StatusCodes.Status403Forbidden, d.Message, d.Code),
            DomainException d => (StatusCodes.Status400BadRequest, d.Message, d.Code),
            _ => (0, string.Empty, string.Empty),
        };
        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } },
        }).ConfigureAwait(false);
    }
}
