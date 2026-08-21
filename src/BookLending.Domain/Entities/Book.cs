namespace BookLending.Domain.Entities;

/// <summary>A physical copy on the shelves. One book, one copy - lending it out makes it unavailable.</summary>
public class Book
{
    private readonly List<Loan> _loans = [];

    public Book(string title, string author, string isbn, DateTime addedAtUtc, int? publishedYear = null, string? genre = null)
    {
        Title = Require(title, nameof(title));
        Author = Require(author, nameof(author));
        Isbn = NormaliseIsbn(isbn);
        AddedAtUtc = addedAtUtc;
        PublishedYear = publishedYear;
        Genre = string.IsNullOrWhiteSpace(genre) ? null : genre.Trim();
    }

    /// <summary>Required by EF Core to materialise instances read from the database.</summary>
    private Book()
    {
        Title = null!;
        Author = null!;
        Isbn = null!;
    }

    public int Id { get; private set; }

    public string Title { get; private set; }

    public string Author { get; private set; }

    /// <summary>Stored without separators so that "978-0-13-235088-4" and "9780132350884" collide on the unique index.</summary>
    public string Isbn { get; private set; }

    public int? PublishedYear { get; private set; }

    public string? Genre { get; private set; }

    public DateTime AddedAtUtc { get; private set; }

    /// <summary>
    /// Every loan this book has ever been part of, most recent last. Availability is not derived
    /// from this collection - it is queried, so that a book with a hundred past loans does not
    /// have to be fully loaded to find out whether it is on the shelf right now.
    /// </summary>
    public IReadOnlyCollection<Loan> Loans => _loans;

    public void UpdateDetails(string title, string author, string isbn, int? publishedYear, string? genre)
    {
        Title = Require(title, nameof(title));
        Author = Require(author, nameof(author));
        Isbn = NormaliseIsbn(isbn);
        PublishedYear = publishedYear;
        Genre = string.IsNullOrWhiteSpace(genre) ? null : genre.Trim();
    }

    /// <summary>Strips the separators people type into ISBNs so the stored form is canonical.</summary>
    public static string NormaliseIsbn(string isbn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isbn);
        return isbn.Replace("-", string.Empty).Replace(" ", string.Empty).ToUpperInvariant();
    }

    private static string Require(string value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        return value.Trim();
    }
}
