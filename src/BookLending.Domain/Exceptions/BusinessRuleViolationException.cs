namespace BookLending.Domain.Exceptions;

/// <summary>
/// Raised when a request is well formed but conflicts with a lending rule, for example
/// borrowing a book that somebody else already has out.
/// </summary>
public sealed class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>
    /// Stable machine readable identifier for the rule that was broken, from
    /// <see cref="DomainErrorCodes"/>. Clients branch on this rather than on the message.
    /// </summary>
    public string Code { get; }
}
