using Microsoft.EntityFrameworkCore;
using BookLending.Application.Abstractions;
using BookLending.Domain.Entities;
using BookLending.Infrastructure.Persistence.Converters;

namespace BookLending.Infrastructure.Persistence;

/// <summary>
/// The lending database. Mapping lives in <see cref="IEntityTypeConfiguration{TEntity}"/> classes
/// alongside this file rather than in <c>OnModelCreating</c>, so each table's rules stay together.
///
/// <para>It doubles as the unit of work: the repositories stage changes on this context, and
/// <see cref="DbContext.SaveChangesAsync(CancellationToken)"/> is what commits them.</para>
/// </summary>
public class LibraryDbContext : DbContext, IUnitOfWork
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Book> Books => Set<Book>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Loan> Loans => Set<Loan>();

    /// <summary>
    /// Saves, translating a unique index violation into the lending rule it was guarding. See
    /// <see cref="UniqueIndexViolationTranslator"/> for why the database gets the last word.
    /// </summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (UniqueIndexViolationTranslator.Translate(exception) is { } violation)
        {
            throw violation;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Every timestamp in this domain is UTC; make sure it still says so after a round trip.
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();
    }
}
