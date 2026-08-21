using BookLending.Domain.Entities;

namespace BookLending.Application.Loans;

public static class LoanMappings
{
    /// <summary>Shapes a loan for the wire. Book and member must already be loaded.</summary>
    /// <param name="loan">The loan.</param>
    /// <param name="utcNow">Reference time for status and overdue days.</param>
    public static LoanDto ToDto(this Loan loan, DateTime utcNow) => new(
        loan.Id,
        loan.BookId,
        loan.Book.Title,
        loan.Book.Isbn,
        loan.MemberId,
        loan.Member.FullName,
        loan.BorrowedAtUtc,
        loan.DueAtUtc,
        loan.ReturnedAtUtc,
        loan.RenewalCount,
        loan.StatusAt(utcNow),
        loan.DaysOverdueAt(utcNow));
}
