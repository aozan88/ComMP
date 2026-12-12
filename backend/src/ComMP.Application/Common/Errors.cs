namespace ComMP.Application.Common;

/// <summary>The caller is not signed in, or the credentials are not valid. Maps to 401.</summary>
public sealed class AuthenticationFailedException(string message = "Authentication failed.") : Exception(message);

/// <summary>The caller lacks the permission at that scope. Maps to 403.</summary>
public sealed class ForbiddenException(string permission) : Exception($"Missing permission {permission}.")
{
    public string Permission { get; } = permission;
}

/// <summary>The resource does not exist or is outside the caller's scope. Maps to 404.</summary>
public sealed class NotFoundException(string resource) : Exception($"{resource} not found.");
