using Microsoft.Extensions.Options;
using NSubstitute;
using BookLending.Application.Abstractions;
using BookLending.Application.Members;
using BookLending.Domain.Entities;
using BookLending.Domain.Exceptions;
using BookLending.Domain.Options;
using BookLending.Tests.Support;

namespace BookLending.Tests.Services;

public class MemberServiceTests
{
    private readonly IMemberRepository _members = Substitute.For<IMemberRepository>();
    private readonly ILoanRepository _loans = Substitute.For<ILoanRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = new(TestData.Now);
    private readonly LendingOptions _lending = new() { MaxActiveLoansPerMember = 5, LoanPeriodDays = 14, MaxRenewals = 2 };

    private MemberService CreateService() =>
        new(_members, _loans, _unitOfWork, _clock, Options.Create(_lending));

    [Fact]
    public async Task CreateAsync_LowerCasesTheEmailAndIssuesACardNumber()
    {
        _members.EmailExistsAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>()).Returns(false);

        var member = await CreateService().CreateAsync(new CreateMemberRequest("Sofia Marino", "Sofia.Marino@Example.COM"), Cancellation.Token);

        Assert.Equal("sofia.marino@example.com", member.Email);
        Assert.StartsWith("MBR-", member.MembershipNumber);
        Assert.True(member.IsActive);
        Assert.Equal(0, member.ActiveLoanCount);
    }

    [Fact]
    public async Task CreateAsync_ChecksTheEmailInItsStoredForm()
    {
        _members.EmailExistsAsync("sofia.marino@example.com", null, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(
            () => CreateService().CreateAsync(new CreateMemberRequest("Sofia Marino", "Sofia.Marino@Example.COM"), Cancellation.Token));

        Assert.Equal(DomainErrorCodes.DuplicateEmail, exception.Code);
        _members.DidNotReceive().Add(Arg.Any<Member>());
    }

    [Fact]
    public async Task DeactivateAsync_RefusesWhileTheMemberStillHasBooksOut()
    {
        var member = TestData.Member();
        _members.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(member);
        _loans.CountActiveLoansAsync(3, Arg.Any<CancellationToken>()).Returns(2);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().DeactivateAsync(3, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.MemberHasActiveLoans, exception.Code);
        Assert.True(member.IsActive);
    }

    [Fact]
    public async Task DeactivateAsync_ClosesTheCardOnceEverythingIsBack()
    {
        var member = TestData.Member();
        _members.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(member);
        _loans.CountActiveLoansAsync(3, Arg.Any<CancellationToken>()).Returns(0);

        await CreateService().DeactivateAsync(3, Cancellation.Token);

        Assert.False(member.IsActive);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_RefusesAMemberWithBorrowingHistory()
    {
        _members.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(TestData.Member());
        _loans.HasAnyLoansForMemberAsync(3, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().DeleteAsync(3, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.MemberHasLoanHistory, exception.Code);
        _members.DidNotReceive().Remove(Arg.Any<Member>());
    }

    [Fact]
    public async Task GetByIdAsync_ReportsWhatIsLeftOfTheBorrowingAllowance()
    {
        var member = TestData.Member();
        _members.GetWithLoanCountsAsync(3, TestData.Now, Arg.Any<CancellationToken>())
            .Returns(new MemberWithLoanCounts(member, ActiveLoanCount: 3, OverdueLoanCount: 1, TotalLoanCount: 11));

        var detail = await CreateService().GetByIdAsync(3, Cancellation.Token);

        Assert.Equal(3, detail.ActiveLoanCount);
        Assert.Equal(1, detail.OverdueLoanCount);
        Assert.Equal(11, detail.TotalLoanCount);
        Assert.Equal(2, detail.RemainingLoanAllowance);
    }

    [Fact]
    public async Task GetByIdAsync_FailsWhenTheMemberDoesNotExist()
    {
        _members.GetWithLoanCountsAsync(3, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((MemberWithLoanCounts?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetByIdAsync(3, Cancellation.Token));
    }
}
