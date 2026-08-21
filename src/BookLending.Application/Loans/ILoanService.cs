using BookLending.Application.Common;
using BookLending.Domain.Exceptions;

namespace BookLending.Application.Loans;

/// <summary>Lending: who may take what off the shelf, and on what terms.</summary>
public interface ILoanService
{
    Task<PagedResult<LoanDto>> SearchAsync(LoanQuery query, CancellationToken cancellationToken = default);

    /// <summary>Every loan that is out and past its due date, soonest due first.</summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Items per page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<PagedResult<LoanDto>> GetOverdueAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>One member's borrowing history.</summary>
    /// <param name="memberId">Member identifier.</param>
    /// <param name="query">Filters and paging; the member filter is set for you.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="NotFoundException">No member has this id.</exception>
    Task<PagedResult<LoanDto>> GetForMemberAsync(int memberId, LoanQuery query, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No loan has this id.</exception>
    Task<LoanDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lends a book to a member, if every lending rule allows it.
    /// </summary>
    /// <param name="request">Which book, which member.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="NotFoundException">The book or the member does not exist.</exception>
    /// <exception cref="BusinessRuleViolationException">
    /// The member is deactivated, the book is already out, the member has reached the borrowing
    /// cap, or they are holding something overdue.
    /// </exception>
    Task<LoanDto> BorrowAsync(BorrowBookRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes a book back. The returned loan carries how late it was, if it was.
    /// </summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="NotFoundException">No loan has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">The loan was already closed.</exception>
    Task<LoanDto> ReturnAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extends a loan by another lending period.
    /// </summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="NotFoundException">No loan has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">
    /// The loan is closed, already overdue, or has used up its renewals.
    /// </exception>
    Task<LoanDto> RenewAsync(int id, CancellationToken cancellationToken = default);
}
