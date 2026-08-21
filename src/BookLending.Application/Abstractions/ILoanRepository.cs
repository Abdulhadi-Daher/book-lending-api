using BookLending.Application.Common;
using BookLending.Application.Loans;
using BookLending.Domain.Entities;

namespace BookLending.Application.Abstractions;

public interface ILoanRepository
{
    /// <summary>Loads a loan with its book and member attached.</summary>
    Task<Loan?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The open loan holding this book, or null if the book is on the shelf.</summary>
    Task<Loan?> GetActiveLoanForBookAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>How many books this member currently has out. Drives the borrowing cap.</summary>
    Task<int> CountActiveLoansAsync(int memberId, CancellationToken cancellationToken = default);

    /// <summary>Whether this member is sitting on something they should have brought back.</summary>
    /// <param name="memberId">The member to check.</param>
    /// <param name="asOfUtc">The moment to measure "overdue" against.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<bool> HasOverdueLoansAsync(int memberId, DateTime asOfUtc, CancellationToken cancellationToken = default);

    /// <summary>Whether this book has ever been lent out. A book with history cannot be deleted.</summary>
    Task<bool> HasAnyLoansForBookAsync(int bookId, CancellationToken cancellationToken = default);

    /// <summary>Whether this member has ever borrowed anything.</summary>
    Task<bool> HasAnyLoansForMemberAsync(int memberId, CancellationToken cancellationToken = default);

    /// <summary>One page of loans, each with its book and member attached.</summary>
    /// <param name="query">Filters and paging.</param>
    /// <param name="asOfUtc">The moment "overdue" is measured against.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<PagedResult<Loan>> SearchAsync(LoanQuery query, DateTime asOfUtc, CancellationToken cancellationToken = default);

    void Add(Loan loan);
}
