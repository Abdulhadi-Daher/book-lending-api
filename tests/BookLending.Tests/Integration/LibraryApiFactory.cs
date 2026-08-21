using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BookLending.Infrastructure.Persistence;

namespace BookLending.Tests.Integration;

/// <summary>
/// Boots the real application in memory against a real LocalDB database.
///
/// <para>A separate database rather than an in-memory provider, because half of what is worth
/// testing here only exists in SQL Server: the filtered unique index that stops a book being lent
/// twice, the restricted foreign keys, the rowversion. An in-memory provider would agree with
/// every one of these tests and prove nothing.</para>
/// </summary>
public sealed class LibraryApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=BookLendingDb_Tests;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=False";

    /// <summary>Matches how the API serialises: camel case, and enums as their names.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" rather than "Development", so the sample seeding in Program.cs stays out of the
        // way and each test starts from exactly the data it arranged.
        builder.UseEnvironment("Testing");

        // The application reads its connection string from configuration, so pointing it at the
        // test database needs no surgery on the service collection.
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionString);
    }

    public async ValueTask InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        // Rebuilt from the migrations, which means the tests also prove the migrations run.
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    /// <summary>Empties the database so the next test starts from nothing.</summary>
    public async Task ResetAsync()
    {
        await ExecuteAsync(async context =>
        {
            // Loans first: the foreign keys are restricted, so books and members cannot go before them.
            await context.Loans.ExecuteDeleteAsync();
            await context.Books.ExecuteDeleteAsync();
            await context.Members.ExecuteDeleteAsync();
        });
    }

    /// <summary>Runs work against the database directly, for arranging state the API cannot create.</summary>
    /// <param name="work">What to do with the context.</param>
    public async Task ExecuteAsync(Func<LibraryDbContext, Task> work)
    {
        await using var scope = Services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<LibraryDbContext>());
    }

    /// <summary>Runs work against the database directly and hands back its result.</summary>
    /// <typeparam name="T">What the work produces.</typeparam>
    /// <param name="work">What to do with the context.</param>
    public async Task<T> ExecuteAsync<T>(Func<LibraryDbContext, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<LibraryDbContext>());
    }
}

/// <summary>
/// Every integration test shares one application and one database, and they run one at a time -
/// they are all reaching for the same tables.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LibraryApiCollection : ICollectionFixture<LibraryApiFactory>
{
    public const string Name = "Library API";
}
