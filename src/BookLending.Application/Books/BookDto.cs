namespace BookLending.Application.Books;

/// <summary>A book as the API returns it, including whether it can be borrowed right now.</summary>
/// <param name="Id">Identifier.</param>
/// <param name="Title">Title.</param>
/// <param name="Author">Author.</param>
/// <param name="Isbn">ISBN, stored without separators.</param>
/// <param name="PublishedYear">Year of publication, when known.</param>
/// <param name="Genre">Genre, when known.</param>
/// <param name="AddedAtUtc">When the library acquired it.</param>
/// <param name="IsOnLoan">True while somebody has it out.</param>
/// <param name="DueAtUtc">When the open loan is due back, or null if the book is available.</param>
public sealed record BookDto(
    int Id,
    string Title,
    string Author,
    string Isbn,
    int? PublishedYear,
    string? Genre,
    DateTime AddedAtUtc,
    bool IsOnLoan,
    DateTime? DueAtUtc);
