using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using BookLending.Application.Abstractions;
using BookLending.Application.Loans;
using BookLending.Domain.Entities;
using BookLending.Domain.Exceptions;
using BookLending.Domain.Options;
using BookLending.Tests.Support;

namespace BookLending.Tests.Services;

/// <summary>
/// One test per lending rule. The repositories are substitutes, so these tests say exactly what
/// the service does with the answers it gets and nothing about how those answers are fetched.
/// </summary>
public class LoanServiceTests
{
    private readonly ILoanRepository _loans = Substitute.For<ILoanRepository>();
    private readonly IBookRepository _books = Substitute.For<IBookRepository>();
    private readonly IMemberRepository _members = Substitute.For<IMemberRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = new(TestData.Now);
    private readonly LendingOptions _lending = new() { MaxActiveLoansPerMember = 5, LoanPeriodDays = 14, MaxRenewals = 2 };

    private readonly Book _book = TestData.Book();
    private readonly Member _member = TestData.Member();

    private LoanService CreateService() =>
        new(_loans, _books, _members, _unitOfWork, _clock, Options.Create(_lending), NullLogger<LoanService>.Instance);

    /// <summary>Sets every repository up to allow the loan, so each test only breaks the one rule it is about.</summary>
    private void ArrangeBorrowableState()
    {
        _books.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_book);
        _members.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(_member);
        _loans.GetActiveLoanForBookAsync(_book.Id, Arg.Any<CancellationToken>()).Returns((Loan?)null);
        _loans.CountActiveLoansAsync(_member.Id, Arg.Any<CancellationToken>()).Returns(0);
        _loans.HasOverdueLoansAsync(_member.Id, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(false);
    }

    private static BorrowBookRequest Request => new(BookId: 1, MemberId: 2);

    [Fact]
    public async Task BorrowAsync_LendsTheBookAndDatesItByTheLendingPeriod()
    {
        ArrangeBorrowableState();

        var loan = await CreateService().BorrowAsync(Request, Cancellation.Token);

        Assert.Equal(TestData.Now, loan.BorrowedAtUtc);
        Assert.Equal(TestData.Now.AddDays(14), loan.DueAtUtc);
        Assert.Null(loan.ReturnedAtUtc);
        Assert.Equal(_book.Title, loan.BookTitle);
        Assert.Equal(_member.FullName, loan.MemberName);

        _loans.Received(1).Add(Arg.Any<Loan>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BorrowAsync_RespectsAConfiguredLendingPeriod()
    {
        _lending.LoanPeriodDays = 7;
        ArrangeBorrowableState();

        var loan = await CreateService().BorrowAsync(Request, Cancellation.Token);

        Assert.Equal(TestData.Now.AddDays(7), loan.DueAtUtc);
    }

    [Fact]
    public async Task BorrowAsync_FailsWhenTheBookDoesNotExist()
    {
        _books.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns((Book?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(nameof(Book), exception.Resource);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BorrowAsync_FailsWhenTheMemberDoesNotExist()
    {
        _books.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(_book);
        _members.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns((Member?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(nameof(Member), exception.Resource);
    }

    [Fact]
    public async Task BorrowAsync_RefusesADeactivatedMember()
    {
        ArrangeBorrowableState();
        _member.Deactivate();

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.MemberInactive, exception.Code);
    }

    [Fact]
    public async Task BorrowAsync_RefusesABookThatIsAlreadyOut()
    {
        ArrangeBorrowableState();
        _loans.GetActiveLoanForBookAsync(_book.Id, Arg.Any<CancellationToken>()).Returns(TestData.Loan(daysAgo: 2));

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.BookAlreadyOnLoan, exception.Code);
        _loans.DidNotReceive().Add(Arg.Any<Loan>());
    }

    [Fact]
    public async Task BorrowAsync_RefusesAMemberAtTheBorrowingCap()
    {
        ArrangeBorrowableState();
        _loans.CountActiveLoansAsync(_member.Id, Arg.Any<CancellationToken>()).Returns(_lending.MaxActiveLoansPerMember);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.LoanLimitReached, exception.Code);
    }

    [Fact]
    public async Task BorrowAsync_AllowsAMemberOneBookBelowTheCap()
    {
        ArrangeBorrowableState();
        _loans.CountActiveLoansAsync(_member.Id, Arg.Any<CancellationToken>()).Returns(_lending.MaxActiveLoansPerMember - 1);

        var loan = await CreateService().BorrowAsync(Request, Cancellation.Token);

        Assert.Equal(TestData.Now.AddDays(14), loan.DueAtUtc);
    }

    [Fact]
    public async Task BorrowAsync_RefusesAMemberHoldingSomethingOverdue()
    {
        ArrangeBorrowableState();
        _loans.HasOverdueLoansAsync(_member.Id, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().BorrowAsync(Request, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.MemberHasOverdueLoan, exception.Code);
    }

    [Fact]
    public async Task BorrowAsync_MeasuresOverdueAgainstTheInjectedClock()
    {
        ArrangeBorrowableState();

        await CreateService().BorrowAsync(Request, Cancellation.Token);

        await _loans.Received(1).HasOverdueLoansAsync(_member.Id, TestData.Now, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReturnAsync_ClosesTheLoanAndReportsHowLateItWas()
    {
        var loan = TestData.Loan(daysAgo: 20, book: _book, member: _member);
        _loans.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(loan);

        var result = await CreateService().ReturnAsync(7, Cancellation.Token);

        // Borrowed twenty days ago on a fourteen day loan, so it is six days late.
        Assert.Equal(TestData.Now, result.ReturnedAtUtc);
        Assert.Equal(6, result.DaysOverdue);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReturnAsync_FailsWhenTheLoanDoesNotExist()
    {
        _loans.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns((Loan?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ReturnAsync(7, Cancellation.Token));
    }

    [Fact]
    public async Task RenewAsync_ExtendsTheLoanAndSaves()
    {
        var loan = TestData.Loan(daysAgo: 2, book: _book, member: _member);
        _loans.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(loan);

        var result = await CreateService().RenewAsync(7, Cancellation.Token);

        Assert.Equal(TestData.Now.AddDays(-2).AddDays(28), result.DueAtUtc);
        Assert.Equal(1, result.RenewalCount);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenewAsync_RefusesAnOverdueLoanWithoutSaving()
    {
        var loan = TestData.Loan(daysAgo: 20, book: _book, member: _member);
        _loans.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(loan);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().RenewAsync(7, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.OverdueLoanCannotBeRenewed, exception.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
