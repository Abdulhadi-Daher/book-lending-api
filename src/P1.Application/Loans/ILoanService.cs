using P1.Domain.Exceptions;

namespace P1.Application.Loans;

/// <summary>Lending: who may take what off the shelf, and on what terms.</summary>
public interface ILoanService
{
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
