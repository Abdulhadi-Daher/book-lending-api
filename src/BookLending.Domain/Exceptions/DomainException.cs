namespace BookLending.Domain.Exceptions;

/// <summary>
/// Base type for every error the domain raises deliberately. Anything deriving from this
/// describes a situation the caller can understand and act on, as opposed to a bug.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }
}
