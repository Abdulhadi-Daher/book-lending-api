using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookLending.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build a context without starting the web host, so migrations can be added
/// from this project directly. Only ever used by the tooling.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    private const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=BookLendingDb;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=False";

    public LibraryDbContext CreateDbContext(string[] args)
    {
        // Point the tooling somewhere else with:
        //   set BOOKLENDING_MIGRATIONS_CONNECTION=Server=...;Database=...
        var connectionString = Environment.GetEnvironmentVariable("BOOKLENDING_MIGRATIONS_CONNECTION")
            ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new LibraryDbContext(options);
    }
}
