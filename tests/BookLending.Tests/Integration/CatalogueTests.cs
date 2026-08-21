using System.Net;
using System.Net.Http.Json;
using BookLending.Application.Books;
using BookLending.Application.Common;
using BookLending.Application.Loans;
using BookLending.Application.Members;
using BookLending.Domain.Exceptions;
using BookLending.Tests.Support;

namespace BookLending.Tests.Integration;

/// <summary>Catalogue and membership over HTTP, including what the API refuses to do.</summary>
public class CatalogueTests : IntegrationTestBase
{
    public CatalogueTests(LibraryApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ABookIsCreatedAndCanBeReadBack()
    {
        var created = await Client.PostAsJsonAsync(
            "/api/books",
            new CreateBookRequest("Piranesi", "Susanna Clarke", "978-1-63557-563-7", 2020, "Fantasy"),
            Cancellation.Token);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var book = await ReadAsync<BookDto>(created);
        Assert.Equal("9781635575637", book.Isbn);   // separators stripped on the way in
        Assert.False(book.IsOnLoan);

        var fetched = await Client.GetAsync(created.Headers.Location, Cancellation.Token);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
    }

    [Fact]
    public async Task TheSameIsbnCannotBeCatalguedTwiceEvenWrittenDifferently()
    {
        await Client.PostAsJsonAsync(
            "/api/books",
            new CreateBookRequest("Piranesi", "Susanna Clarke", "9781635575637", 2020, "Fantasy"),
            Cancellation.Token);

        var response = await Client.PostAsJsonAsync(
            "/api/books",
            new CreateBookRequest("Piranesi", "Susanna Clarke", "978-1-63557-563-7", 2020, "Fantasy"),
            Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.DuplicateIsbn, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AMistypedIsbnIsRejectedOnItsCheckDigit()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/books",
            new CreateBookRequest("Piranesi", "Susanna Clarke", "978-1-63557-563-9"),
            Cancellation.Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await ReadAsync<ValidationProblemShape>(response);
        Assert.Contains("Isbn", problem.Errors.Keys);
    }

    [Fact]
    public async Task AnEmptyNameAndABadEmailAreBothReported()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/members",
            new CreateMemberRequest(string.Empty, "not-an-email"),
            Cancellation.Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await ReadAsync<ValidationProblemShape>(response);
        Assert.Contains("FullName", problem.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
    }

    [Fact]
    public async Task AnUnknownBookIsANotFoundProblem()
    {
        var response = await Client.GetAsync("/api/books/999999", Cancellation.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("not_found", await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AnUnknownMembersLoansAreANotFoundProblemRatherThanAnEmptyPage()
    {
        var response = await Client.GetAsync("/api/members/999999/loans", Cancellation.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ABookOnLoanCannotBeDeleted()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 1);

        var response = await Client.DeleteAsync($"/api/books/{bookId}", Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.BookOnLoanCannotBeDeleted, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AMemberHoldingBooksCannotBeDeactivated()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 1);

        var response = await Client.PostAsync($"/api/members/{memberId}/deactivate", content: null, Cancellation.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(DomainErrorCodes.MemberHasActiveLoans, await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task SearchingPagesAndFiltersByAvailability()
    {
        var borrowed = await GivenBookAsync("Dune", "9780441013593");
        await GivenBookAsync("Piranesi", "9781635575637");
        await GivenBookAsync("Refactoring", "9780134757599");
        var memberId = await GivenMemberAsync();
        await GivenLoanStartedDaysAgoAsync(borrowed, memberId, daysAgo: 1);

        var all = await ReadAsync<PagedResult<BookDto>>(await Client.GetAsync("/api/books?pageSize=2", Cancellation.Token));
        Assert.Equal(3, all.TotalCount);
        Assert.Equal(2, all.Items.Count);
        Assert.Equal(2, all.TotalPages);
        Assert.True(all.HasNextPage);

        var available = await ReadAsync<PagedResult<BookDto>>(await Client.GetAsync("/api/books?availableOnly=true", Cancellation.Token));
        Assert.Equal(2, available.TotalCount);
        Assert.DoesNotContain(available.Items, b => b.Id == borrowed);

        var searched = await ReadAsync<PagedResult<BookDto>>(await Client.GetAsync("/api/books?search=Dune", Cancellation.Token));
        var found = Assert.Single(searched.Items);
        Assert.True(found.IsOnLoan);
        Assert.NotNull(found.DueAtUtc);
    }

    [Fact]
    public async Task AMembersHistoryListsWhatTheyHaveBorrowed()
    {
        var bookId = await GivenBookAsync();
        var memberId = await GivenMemberAsync();
        await GivenLoanStartedDaysAgoAsync(bookId, memberId, daysAgo: 3);

        var loans = await ReadAsync<PagedResult<LoanDto>>(
            await Client.GetAsync($"/api/members/{memberId}/loans", Cancellation.Token));

        var loan = Assert.Single(loans.Items);
        Assert.Equal(bookId, loan.BookId);

        var member = await ReadAsync<MemberDetailDto>(await Client.GetAsync($"/api/members/{memberId}", Cancellation.Token));
        Assert.Equal(1, member.ActiveLoanCount);
        Assert.Equal(0, member.OverdueLoanCount);
        Assert.Equal(4, member.RemainingLoanAllowance);
    }

    [Fact]
    public async Task PagingBeyondTheAllowedPageSizeIsRejected()
    {
        var response = await Client.GetAsync("/api/books?pageSize=5000", Cancellation.Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await ReadAsync<ValidationProblemShape>(response);
        Assert.Contains("PageSize", problem.Errors.Keys);
    }

    /// <summary>The parts of a validation problem response these tests assert on.</summary>
    private sealed record ValidationProblemShape(string Title, int Status, Dictionary<string, string[]> Errors);
}
