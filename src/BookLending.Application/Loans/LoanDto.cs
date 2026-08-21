using BookLending.Domain.Enums;

namespace BookLending.Application.Loans;

/// <summary>A loan as the API returns it, with the overdue arithmetic already done.</summary>
/// <param name="Id">Identifier.</param>
/// <param name="BookId">The book on loan.</param>
/// <param name="BookTitle">Its title.</param>
/// <param name="BookIsbn">Its ISBN.</param>
/// <param name="MemberId">The member holding it.</param>
/// <param name="MemberName">Their name.</param>
/// <param name="BorrowedAtUtc">When it went out.</param>
/// <param name="DueAtUtc">When it is due back, including any renewals.</param>
/// <param name="ReturnedAtUtc">When it came back, or null while it is still out.</param>
/// <param name="RenewalCount">How many times it has been extended.</param>
/// <param name="Status">Active, Overdue or Returned, as of the moment the request was served.</param>
/// <param name="DaysOverdue">
/// Days past due: how late it is now for an open loan, how late it was for a returned one, zero
/// when it is neither.
/// </param>
public sealed record LoanDto(
    int Id,
    int BookId,
    string BookTitle,
    string BookIsbn,
    int MemberId,
    string MemberName,
    DateTime BorrowedAtUtc,
    DateTime DueAtUtc,
    DateTime? ReturnedAtUtc,
    int RenewalCount,
    LoanStatus Status,
    int DaysOverdue);
