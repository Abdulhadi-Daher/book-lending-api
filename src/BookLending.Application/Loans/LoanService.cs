using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BookLending.Application.Abstractions;
using BookLending.Application.Common;
using BookLending.Domain.Entities;
using BookLending.Domain.Enums;
using BookLending.Domain.Exceptions;
using BookLending.Domain.Options;

namespace BookLending.Application.Loans;

/// <summary>
/// Where the lending rules live. The controller does no checking of its own and the entities only
/// guard their own state; deciding whether a particular member may take a particular book is a
/// question about several records at once, so it is answered here.
/// </summary>
public sealed class LoanService : ILoanService
{
    private readonly ILoanRepository _loans;
    private readonly IBookRepository _books;
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly LendingOptions _lending;
    private readonly ILogger<LoanService> _logger;

    public LoanService(
        ILoanRepository loans,
        IBookRepository books,
        IMemberRepository members,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<LendingOptions> lending,
        ILogger<LoanService> logger)
    {
        _loans = loans;
        _books = books;
        _members = members;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _lending = lending.Value;
        _logger = logger;
    }

    public async Task<PagedResult<LoanDto>> SearchAsync(LoanQuery query, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var page = await _loans.SearchAsync(query.Normalise(), now, cancellationToken);

        return page.Map(loan => loan.ToDto(now));
    }

    public Task<PagedResult<LoanDto>> GetOverdueAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default) =>
        SearchAsync(new LoanQuery(Status: LoanStatus.Overdue, Page: page, PageSize: pageSize), cancellationToken);

    public async Task<PagedResult<LoanDto>> GetForMemberAsync(int memberId, LoanQuery query, CancellationToken cancellationToken = default)
    {
        // An unknown member is a 404, not an empty list: the two mean very different things to
        // whoever is asking.
        if (await _members.GetByIdAsync(memberId, cancellationToken) is null)
        {
            throw new NotFoundException(nameof(Member), memberId);
        }

        return await SearchAsync(query with { MemberId = memberId }, cancellationToken);
    }

    public async Task<LoanDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var loan = await _loans.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Loan), id);

        return loan.ToDto(_clock.UtcNow);
    }

    public async Task<LoanDto> BorrowAsync(BorrowBookRequest request, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var book = await _books.GetByIdAsync(request.BookId, cancellationToken)
            ?? throw new NotFoundException(nameof(Book), request.BookId);

        var member = await _members.GetByIdAsync(request.MemberId, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), request.MemberId);

        // Checked in the order a librarian would: is this card any good, is the book even here,
        // is this person allowed another one, and have they got something they should have brought
        // back already.
        if (!member.IsActive)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.MemberInactive,
                $"{member.FullName} has a deactivated membership and cannot borrow.");
        }

        if (await _loans.GetActiveLoanForBookAsync(book.Id, cancellationToken) is not null)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.BookAlreadyOnLoan,
                $"{book.Title} is already on loan and cannot be borrowed until it is returned.");
        }

        var activeLoans = await _loans.CountActiveLoansAsync(member.Id, cancellationToken);
        if (activeLoans >= _lending.MaxActiveLoansPerMember)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.LoanLimitReached,
                $"{member.FullName} already has {activeLoans} book(s) out, which is the limit of {_lending.MaxActiveLoansPerMember}.");
        }

        if (await _loans.HasOverdueLoansAsync(member.Id, now, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.MemberHasOverdueLoan,
                $"{member.FullName} is holding an overdue book and cannot borrow again until it is returned.");
        }

        var loan = Loan.Start(book, member, now, _lending.LoanPeriodDays);

        _loans.Add(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Book {BookId} lent to member {MemberId} as loan {LoanId}, due {DueAtUtc:u}.",
            book.Id,
            member.Id,
            loan.Id,
            loan.DueAtUtc);

        return loan.ToDto(now);
    }

    public async Task<LoanDto> ReturnAsync(int id, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var loan = await _loans.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Loan), id);

        // Returning twice is the entity's own business - closing a closed loan is a question about
        // one record, so Loan guards it and this method just carries the answer out.
        loan.Return(now);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Loan {LoanId} returned {DaysOverdue} day(s) overdue.",
            loan.Id,
            loan.DaysOverdueAt(now));

        return loan.ToDto(now);
    }

    public async Task<LoanDto> RenewAsync(int id, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var loan = await _loans.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Loan), id);

        loan.Renew(now, _lending.LoanPeriodDays, _lending.MaxRenewals);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Loan {LoanId} renewed for the {RenewalCount} time, now due {DueAtUtc:u}.",
            loan.Id,
            loan.RenewalCount,
            loan.DueAtUtc);

        return loan.ToDto(now);
    }
}
