using BookLending.Domain.Enums;
using BookLending.Domain.Exceptions;

namespace BookLending.Domain.Entities;

/// <summary>
/// One book in the hands of one member for a fixed period. The join between <see cref="Book"/>
/// and <see cref="Member"/>, but with a life of its own: it is due, it can run late, and it can
/// be extended.
/// </summary>
public class Loan
{
    private Loan(Book book, Member member, DateTime borrowedAtUtc, DateTime dueAtUtc)
    {
        Book = book;
        Member = member;
        BorrowedAtUtc = borrowedAtUtc;
        DueAtUtc = dueAtUtc;
    }

    /// <summary>Required by EF Core to materialise instances read from the database.</summary>
    private Loan()
    {
    }

    public int Id { get; private set; }

    public int BookId { get; private set; }

    public Book Book { get; private set; } = null!;

    public int MemberId { get; private set; }

    public Member Member { get; private set; } = null!;

    public DateTime BorrowedAtUtc { get; private set; }

    /// <summary>The moment the book turns overdue. Extended by <see cref="Renew"/>.</summary>
    public DateTime DueAtUtc { get; private set; }

    /// <summary>Null while the book is still out; set once, when it comes back.</summary>
    public DateTime? ReturnedAtUtc { get; private set; }

    /// <summary>How many times this loan has already been extended.</summary>
    public int RenewalCount { get; private set; }

    /// <summary>
    /// SQL Server rowversion. Two librarians checking the same book in at the same time is a real
    /// scenario, and this turns the second one into a concurrency conflict instead of a lost update.
    /// </summary>
    public byte[] RowVersion { get; private set; } = [];

    public bool IsReturned => ReturnedAtUtc.HasValue;

    /// <summary>Opens a loan running for <paramref name="loanPeriodDays"/> days from <paramref name="nowUtc"/>.</summary>
    public static Loan Start(Book book, Member member, DateTime nowUtc, int loanPeriodDays)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(member);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(loanPeriodDays);

        return new Loan(book, member, nowUtc, nowUtc.AddDays(loanPeriodDays));
    }

    /// <summary>Still out and already past its due date.</summary>
    public bool IsOverdueAt(DateTime utcNow) => !IsReturned && utcNow > DueAtUtc;

    /// <summary>Came back after its due date.</summary>
    public bool WasReturnedLate => ReturnedAtUtc > DueAtUtc;

    /// <summary>
    /// Days the book is, or was, past due - counted from the due date to the return (for a closed
    /// loan) or to <paramref name="utcNow"/> (for an open one). Part days count as whole days,
    /// which is how a library charges for them: one hour late is one day overdue.
    /// </summary>
    public int DaysOverdueAt(DateTime utcNow)
    {
        var reference = ReturnedAtUtc ?? utcNow;
        return reference <= DueAtUtc ? 0 : (int)Math.Ceiling((reference - DueAtUtc).TotalDays);
    }

    public LoanStatus StatusAt(DateTime utcNow) => IsReturned
        ? LoanStatus.Returned
        : IsOverdueAt(utcNow) ? LoanStatus.Overdue : LoanStatus.Active;

    /// <summary>Closes the loan and puts the book back on the shelf.</summary>
    /// <exception cref="BusinessRuleViolationException">The loan was already closed.</exception>
    public void Return(DateTime utcNow)
    {
        if (IsReturned)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.LoanAlreadyReturned,
                $"Loan {Id} was already returned on {ReturnedAtUtc:u}.");
        }

        ReturnedAtUtc = utcNow;
    }

    /// <summary>
    /// Pushes the due date out by another lending period. Extending runs from the current due date
    /// rather than from today, so renewing early does not shorten the loan.
    /// </summary>
    /// <exception cref="BusinessRuleViolationException">
    /// The loan is closed, already overdue, or has used up its renewals.
    /// </exception>
    public void Renew(DateTime utcNow, int loanPeriodDays, int maxRenewals)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(loanPeriodDays);

        if (IsReturned)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.LoanAlreadyReturned,
                $"Loan {Id} was already returned and cannot be renewed.");
        }

        if (IsOverdueAt(utcNow))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.OverdueLoanCannotBeRenewed,
                $"Loan {Id} is overdue and must be returned before it can be renewed.");
        }

        if (RenewalCount >= maxRenewals)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.RenewalLimitReached,
                $"Loan {Id} has already been renewed {RenewalCount} time(s), the maximum is {maxRenewals}.");
        }

        DueAtUtc = DueAtUtc.AddDays(loanPeriodDays);
        RenewalCount++;
    }
}
