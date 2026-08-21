namespace BookLending.Application.Members;

/// <summary>Filters and paging for a member search.</summary>
/// <param name="Search">Matched against name, email and membership number.</param>
/// <param name="ActiveOnly">When true, hides members whose cards have been deactivated.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Items per page.</param>
public sealed record MemberQuery(
    string? Search = null,
    bool ActiveOnly = false,
    int Page = 1,
    int PageSize = 20);
