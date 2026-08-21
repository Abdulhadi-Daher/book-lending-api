using BookLending.Domain.Enums;

namespace BookLending.Application.Loans;

/// <summary>Filters and paging for a loan search.</summary>
/// <param name="Status">Narrows to active, overdue or returned loans.</param>
/// <param name="MemberId">Narrows to one member.</param>
/// <param name="BookId">Narrows to one book, which is how you read its lending history.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Items per page.</param>
public sealed record LoanQuery(
    LoanStatus? Status = null,
    int? MemberId = null,
    int? BookId = null,
    int Page = 1,
    int PageSize = 20);
