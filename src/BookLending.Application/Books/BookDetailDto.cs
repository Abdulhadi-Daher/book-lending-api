namespace BookLending.Application.Books;

/// <summary>A single book, with the loan holding it if there is one.</summary>
/// <param name="Id">Identifier.</param>
/// <param name="Title">Title.</param>
/// <param name="Author">Author.</param>
/// <param name="Isbn">ISBN, stored without separators.</param>
/// <param name="PublishedYear">Year of publication, when known.</param>
/// <param name="Genre">Genre, when known.</param>
/// <param name="AddedAtUtc">When the library acquired it.</param>
/// <param name="ActiveLoan">The open loan, or null if the book is on the shelf.</param>
public sealed record BookDetailDto(
    int Id,
    string Title,
    string Author,
    string Isbn,
    int? PublishedYear,
    string? Genre,
    DateTime AddedAtUtc,
    ActiveLoanSummaryDto? ActiveLoan)
{
    /// <summary>Convenience flag for clients that only care whether they can borrow it.</summary>
    public bool IsOnLoan => ActiveLoan is not null;
}

/// <summary>Who has the book and when it is due.</summary>
/// <param name="LoanId">Identifier of the open loan.</param>
/// <param name="MemberId">Identifier of the member holding it.</param>
/// <param name="MemberName">Name of the member holding it.</param>
/// <param name="BorrowedAtUtc">When it went out.</param>
/// <param name="DueAtUtc">When it is due back.</param>
/// <param name="IsOverdue">Whether it is already late.</param>
/// <param name="DaysOverdue">How many days late, zero when it is not.</param>
public sealed record ActiveLoanSummaryDto(
    int LoanId,
    int MemberId,
    string MemberName,
    DateTime BorrowedAtUtc,
    DateTime DueAtUtc,
    bool IsOverdue,
    int DaysOverdue);
