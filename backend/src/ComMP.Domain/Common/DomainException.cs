namespace ComMP.Domain.Common;

/// <summary>A business rule was violated. The message is safe to show to the caller.</summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
