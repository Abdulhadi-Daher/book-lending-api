namespace BookLending.Domain.Exceptions;

/// <summary>Raised when an entity referenced by a request does not exist.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string resource, object key)
        : base($"{resource} '{key}' was not found.")
    {
        Resource = resource;
        Key = key;
    }

    /// <summary>The kind of entity that was looked up, for example "Book".</summary>
    public string Resource { get; }

    /// <summary>The identifier that produced no match.</summary>
    public object Key { get; }
}
