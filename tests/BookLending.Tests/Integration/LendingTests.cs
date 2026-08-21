using System.Net;
using System.Net.Http.Json;
using BookLending.Application.Common;
using BookLending.Application.Loans;
using BookLending.Domain.Entities;
using BookLending.Domain.Enums;
using BookLending.Domain.Exceptions;
using BookLending.Tests.Support;

namespace BookLending.Tests.Integration;

/// <summary>The lending rules, exercised over HTTP against a real database.</summary>
public class LendingTests : IntegrationTestBase
{
    public LendingTests(LibraryApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ABookCanBeBorrowedAndReturned()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();

        var borrowed = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, memberId), Cancellation.Token);
        Assert.Equal(HttpStatusCode.Created, borrowed.StatusCode);

        var loan = await ReadAsync<LoanDto>(borrowed);
        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.Equal(loan.BorrowedAtUtc.AddDays(14), loan.DueAtUtc);
        Assert.Equal($"/api/loans/{loan.Id}", borrowed.Headers.Location?.AbsolutePath);

        // The book now reports who has it.
        var detail = await Client.GetAsync($"/api/books/{bookId}", Cancellation.Token);
        var book = await ReadAsync<BookDetailShape>(detail);
        Assert.True(book.IsOnLoan);
        Assert.Equal(memberId, book.ActiveLoan!.MemberId);

        var returned = await Client.PostAsync($"/api/loans/{loan.Id}/return", content: null, Cancellation.Token);
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);

        var closed = await ReadAsync<LoanDto>(returned);
        Assert.Equal(LoanStatus.Returned, closed.Status);
        Assert.Equal(0, closed.DaysOverdue);

        // And it is back on the shelf.
        var available = await Client.GetAsync("/api/books?availableOnly=true", Cancellation.Token);
        var page = await ReadAsync<PagedResult<BookListShape>>(available);
        Assert.Contains(page.Items, b => b.Id == bookId);
    }

    [Fact]
    public async Task ABookOnLoanCannotBeBorrowedAgain()
    {
        var bookId = await GivenBookAsync();
        var first = await GivenMemberAsync("first@example.com");
        var second = await GivenMemberAsync("second@example.com");

        await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, first), Cancellation.Token);
        var response = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, second), Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.BookAlreadyOnLoan, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AMemberCannotExceedTheBorrowingCap()
    {
        var memberId = await GivenMemberAsync();

        // Five is the configured cap, so the sixth has to be refused.
        for (var i = 1; i <= 5; i++)
        {
            var bookId = await GivenBookAsync($"Book {i}", ValidIsbns[i - 1]);
            var allowed = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, memberId), Cancellation.Token);
            Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        }

        var sixth = await GivenBookAsync("Book 6", ValidIsbns[5]);
        var response = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(sixth, memberId), Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.LoanLimitReached, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AMemberHoldingSomethingOverdueCannotBorrowAgain()
    {
        var overdueBook = await GivenBookAsync("Overdue Book", ValidIsbns[0]);
        var memberId = await GivenMemberAsync();
        await GivenLoanStartedDaysAgoAsync(overdueBook, memberId, daysAgo: 40);

        var another = await GivenBookAsync("Another Book", ValidIsbns[1]);
        var response = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(another, memberId), Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.MemberHasOverdueLoan, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task ADeactivatedMemberCannotBorrow()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync(active: false);

        var response = await Client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, memberId), Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.MemberInactive, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AnOverdueLoanIsListedAndCountsItsDays()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        var loanId = await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 20);

        var response = await Client.GetAsync("/api/loans/overdue", Cancellation.Token);
        var page = await ReadAsync<PagedResult<LoanDto>>(response);

        var loan = Assert.Single(page.Items);
        Assert.Equal(loanId, loan.Id);
        Assert.Equal(LoanStatus.Overdue, loan.Status);

        // Twenty days ago on a fourteen day loan is six days and change past due, and part days
        // count as whole days.
        Assert.Equal(7, loan.DaysOverdue);
    }

    [Fact]
    public async Task AReturnedLoanCannotBeReturnedTwice()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        var loanId = await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 1);

        await Client.PostAsync($"/api/loans/{loanId}/return", content: null, Cancellation.Token);
        var response = await Client.PostAsync($"/api/loans/{loanId}/return", content: null, Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.LoanAlreadyReturned, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AnOverdueLoanCannotBeRenewed()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        var loanId = await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 20);

        var response = await Client.PostAsync($"/api/loans/{loanId}/renew", content: null, Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.OverdueLoanCannotBeRenewed, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task RenewingPushesTheDueDateOut()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        var loanId = await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 1);

        var before = await ReadAsync<LoanDto>(await Client.GetAsync($"/api/loans/{loanId}", Cancellation.Token));
        var after = await ReadAsync<LoanDto>(await Client.PostAsync($"/api/loans/{loanId}/renew", content: null, Cancellation.Token));

        Assert.Equal(before.DueAtUtc.AddDays(14), after.DueAtUtc);
        Assert.Equal(1, after.RenewalCount);
    }

    [Fact]
    public async Task TheDatabaseRefusesASecondOpenLoanOnTheSameBook()
    {
        // The service checks this before saving, so the only way to reach the index is to go round
        // the service - which is exactly what two simultaneous requests would do.
        var bookId = await GivenBookAsync();
        var first = await GivenMemberAsync("first@example.com");
        var second = await GivenMemberAsync("second@example.com");

        await GivenLoanStartedDaysAgoAsync(bookId, first, daysAgo: 1);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(
            () => GivenLoanStartedDaysAgoAsync(bookId, second, daysAgo: 0));

        Assert.Equal(DomainErrorCodes.BookAlreadyOnLoan, exception.Code);
    }

    /// <summary>Real ISBN-13s, since the API checks the check digit.</summary>
    private static readonly string[] ValidIsbns =
    [
        "9780201616224",
        "9780132350884",
        "9780321125217",
        "9780134757599",
        "9781449373320",
        "9780201835953",
        "9780441013593"
    ];

    /// <summary>Only the parts of the book detail response these tests look at.</summary>
    private sealed record BookDetailShape(int Id, bool IsOnLoan, ActiveLoanShape? ActiveLoan);

    private sealed record ActiveLoanShape(int LoanId, int MemberId, string MemberName, bool IsOverdue, int DaysOverdue);

    private sealed record BookListShape(int Id, string Title, bool IsOnLoan);
}
