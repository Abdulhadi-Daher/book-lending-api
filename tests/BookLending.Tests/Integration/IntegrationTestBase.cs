using System.Net.Http.Json;
using BookLending.Domain.Entities;
using BookLending.Tests.Support;

namespace BookLending.Tests.Integration;

/// <summary>
/// Shared plumbing: a client, an empty database at the start of every test, and helpers for
/// putting books and members in place.
/// </summary>
[Collection(LibraryApiCollection.Name)]
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected IntegrationTestBase(LibraryApiFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected LibraryApiFactory Factory { get; }

    protected HttpClient Client { get; }

    public async ValueTask InitializeAsync() => await Factory.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Puts a book on the shelves without going through the API.</summary>
    protected Task<int> GivenBookAsync(string title = "Clean Code", string isbn = "978-0-13-235088-4") =>
        Factory.ExecuteAsync(async context =>
        {
            var book = TestData.Book(title: title, isbn: isbn);
            context.Books.Add(book);
            await context.SaveChangesAsync(Cancellation.Token);
            return book.Id;
        });

    /// <summary>Issues a library card without going through the API.</summary>
    protected Task<int> GivenMemberAsync(string email = "amina.haddad@example.com", bool active = true) =>
        Factory.ExecuteAsync(async context =>
        {
            var member = TestData.Member(email: email, membershipNumber: $"MBR-{Guid.NewGuid().ToString("N")[..8]}");

            if (!active)
            {
                member.Deactivate();
            }

            context.Members.Add(member);
            await context.SaveChangesAsync(Cancellation.Token);
            return member.Id;
        });

    /// <summary>
    /// Opens a loan that started in the past, which is the only way to arrange an overdue book:
    /// the API can only lend things as of now.
    /// </summary>
    /// <param name="bookId">The book to lend.</param>
    /// <param name="memberId">The member borrowing it.</param>
    /// <param name="daysAgo">How long ago the loan started.</param>
    protected Task<int> GivenLoanStartedDaysAgoAsync(int bookId, int memberId, int daysAgo) =>
        Factory.ExecuteAsync(async context =>
        {
            var book = await context.Books.FindAsync([bookId], Cancellation.Token);
            var member = await context.Members.FindAsync([memberId], Cancellation.Token);

            // Backed off by an hour so the loan sits well inside a day rather than exactly on its
            // boundary: part days round up, and a test that starts a loan exactly six days past due
            // would flip between six and seven depending on how long the arrangement itself took.
            var startedAt = DateTime.UtcNow.AddDays(-daysAgo).AddHours(-1);

            var loan = Loan.Start(book!, member!, startedAt, loanPeriodDays: 14);
            context.Loans.Add(loan);
            await context.SaveChangesAsync(Cancellation.Token);

            return loan.Id;
        });

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(LibraryApiFactory.Json, Cancellation.Token);
        Assert.NotNull(value);
        return value;
    }

    /// <summary>Pulls the machine-readable rule code out of a problem details response.</summary>
    protected async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        var problem = await ReadAsync<Dictionary<string, System.Text.Json.JsonElement>>(response);
        return problem.TryGetValue("code", out var code) ? code.GetString() : null;
    }
}
