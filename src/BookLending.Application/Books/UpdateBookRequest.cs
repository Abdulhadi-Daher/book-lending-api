namespace BookLending.Application.Books;

/// <summary>The editable details of an existing book.</summary>
/// <param name="Title">Title.</param>
/// <param name="Author">Author.</param>
/// <param name="Isbn">ISBN, with or without separators.</param>
/// <param name="PublishedYear">Year of publication, optional.</param>
/// <param name="Genre">Genre, optional.</param>
public sealed record UpdateBookRequest(
    string Title,
    string Author,
    string Isbn,
    int? PublishedYear = null,
    string? Genre = null);
