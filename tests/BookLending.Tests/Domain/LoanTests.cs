using BookLending.Domain.Enums;
using BookLending.Domain.Exceptions;
using BookLending.Tests.Support;

namespace BookLending.Tests.Domain;

/// <summary>
/// The arithmetic a library argues about: when a book is late, by how much, and what may still be
/// done with the loan. No database and no service in sight.
/// </summary>
public class LoanTests
{
    private static readonly DateTime Now = TestData.Now;

    [Fact]
    public void Start_SetsDueDateOneLendingPeriodOut()
    {
        var loan = BookLending.Domain.Entities.Loan.Start(TestData.Book(), TestData.Member(), Now, loanPeriodDays: 14);

        Assert.Equal(Now, loan.BorrowedAtUtc);
        Assert.Equal(Now.AddDays(14), loan.DueAtUtc);
        Assert.False(loan.IsReturned);
        Assert.Equal(0, loan.RenewalCount);
    }

    [Fact]
    public void Start_RejectsANonPositiveLendingPeriod()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BookLending.Domain.Entities.Loan.Start(TestData.Book(), TestData.Member(), Now, loanPeriodDays: 0));
    }

    [Fact]
    public void IsOverdueAt_IsFalseOnTheDueDateItself()
    {
        var loan = TestData.Loan();

        Assert.False(loan.IsOverdueAt(loan.DueAtUtc));
        Assert.Equal(LoanStatus.Active, loan.StatusAt(loan.DueAtUtc));
    }

    [Fact]
    public void IsOverdueAt_IsTrueTheMomentAfter()
    {
        var loan = TestData.Loan();

        Assert.True(loan.IsOverdueAt(loan.DueAtUtc.AddSeconds(1)));
        Assert.Equal(LoanStatus.Overdue, loan.StatusAt(loan.DueAtUtc.AddSeconds(1)));
    }

    [Theory]
    [InlineData(0, 0)]      // exactly due
    [InlineData(1, 1)]      // one hour late still counts as a day
    [InlineData(24, 1)]     // and so does a full day
    [InlineData(25, 2)]     // a day and an hour is two
    [InlineData(72, 3)]
    public void DaysOverdueAt_CountsPartDaysAsWholeDays(int hoursPastDue, int expectedDays)
    {
        var loan = TestData.Loan();

        Assert.Equal(expectedDays, loan.DaysOverdueAt(loan.DueAtUtc.AddHours(hoursPastDue)));
    }

    [Fact]
    public void DaysOverdueAt_MeasuresAReturnedLoanAtItsReturn()
    {
        var loan = TestData.Loan();
        loan.Return(loan.DueAtUtc.AddDays(3));

        // Three days late when it came back, and it stays three days late however long ago that was.
        Assert.Equal(3, loan.DaysOverdueAt(loan.DueAtUtc.AddDays(300)));
        Assert.True(loan.WasReturnedLate);
    }

    [Fact]
    public void DaysOverdueAt_IsZeroForALoanReturnedOnTime()
    {
        var loan = TestData.Loan();
        loan.Return(loan.DueAtUtc.AddDays(-1));

        Assert.Equal(0, loan.DaysOverdueAt(Now.AddYears(1)));
        Assert.False(loan.WasReturnedLate);
        Assert.Equal(LoanStatus.Returned, loan.StatusAt(Now.AddYears(1)));
    }

    [Fact]
    public void Return_ClosesTheLoan()
    {
        var loan = TestData.Loan();

        loan.Return(Now.AddDays(2));

        Assert.True(loan.IsReturned);
        Assert.Equal(Now.AddDays(2), loan.ReturnedAtUtc);
    }

    [Fact]
    public void Return_RefusesToCloseAClosedLoan()
    {
        var loan = TestData.Loan();
        loan.Return(Now.AddDays(2));

        var exception = Assert.Throws<BusinessRuleViolationException>(() => loan.Return(Now.AddDays(3)));

        Assert.Equal(DomainErrorCodes.LoanAlreadyReturned, exception.Code);
    }

    [Fact]
    public void Renew_ExtendsFromTheDueDateNotFromToday()
    {
        var loan = TestData.Loan();
        var originalDue = loan.DueAtUtc;

        // Renewed on day one of a fourteen day loan; renewing early must not cost the borrower time.
        loan.Renew(Now.AddDays(1), loanPeriodDays: 14, maxRenewals: 2);

        Assert.Equal(originalDue.AddDays(14), loan.DueAtUtc);
        Assert.Equal(1, loan.RenewalCount);
    }

    [Fact]
    public void Renew_RefusesOnceTheLoanIsOverdue()
    {
        var loan = TestData.Loan();

        var exception = Assert.Throws<BusinessRuleViolationException>(() =>
            loan.Renew(loan.DueAtUtc.AddDays(1), loanPeriodDays: 14, maxRenewals: 2));

        Assert.Equal(DomainErrorCodes.OverdueLoanCannotBeRenewed, exception.Code);
    }

    [Fact]
    public void Renew_RefusesPastTheRenewalLimit()
    {
        var loan = TestData.Loan();
        loan.Renew(Now, loanPeriodDays: 14, maxRenewals: 2);
        loan.Renew(Now, loanPeriodDays: 14, maxRenewals: 2);

        var exception = Assert.Throws<BusinessRuleViolationException>(() =>
            loan.Renew(Now, loanPeriodDays: 14, maxRenewals: 2));

        Assert.Equal(DomainErrorCodes.RenewalLimitReached, exception.Code);
        Assert.Equal(2, loan.RenewalCount);
    }

    [Fact]
    public void Renew_RefusesOnAReturnedLoan()
    {
        var loan = TestData.Loan();
        loan.Return(Now.AddDays(1));

        var exception = Assert.Throws<BusinessRuleViolationException>(() =>
            loan.Renew(Now.AddDays(2), loanPeriodDays: 14, maxRenewals: 2));

        Assert.Equal(DomainErrorCodes.LoanAlreadyReturned, exception.Code);
    }
}
