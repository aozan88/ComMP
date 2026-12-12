namespace ComMP.Application.Common;

/// <summary>The signed-in caller, from the validated access token.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid? UserAccountId { get; }

    Guid? PersonId { get; }

    string? CorrelationId { get; }

    Guid RequirePersonId() => PersonId ?? throw new AuthenticationFailedException();

    Guid RequireUserAccountId() => UserAccountId ?? throw new AuthenticationFailedException();
}
