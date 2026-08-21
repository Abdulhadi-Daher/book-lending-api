namespace BookLending.Application.Books;

/// <summary>Filters and paging for a book search. Every field is optional.</summary>
/// <param name="Search">Matched against title, author and ISBN.</param>
/// <param name="Author">Narrows to one author.</param>
/// <param name="AvailableOnly">When true, hides books that are currently out on loan.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Items per page.</param>
public sealed record BookQuery(
    string? Search = null,
    string? Author = null,
    bool AvailableOnly = false,
    int Page = 1,
    int PageSize = 20);
