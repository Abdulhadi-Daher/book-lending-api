using Microsoft.EntityFrameworkCore;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence;

/// <summary>
/// Puts a believable library in the database so the API is worth clicking around in on a fresh
/// clone: books on the shelf, books out on loan, one that is comfortably overdue, and one that
/// has already been brought back.
/// </summary>
public static class DbInitializer
{
    /// <summary>Seeds the sample library, unless there is already data there.</summary>
    /// <param name="context">The context to seed.</param>
    /// <param name="utcNow">Reference time, so the seeded loans sit sensibly around today.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public static async Task SeedAsync(LibraryDbContext context, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (await context.Books.AnyAsync(cancellationToken))
        {
            return;
        }

        var books = new[]
        {
            new Book("The Pragmatic Programmer", "Andrew Hunt", "978-0-201-61622-4", utcNow.AddDays(-400), 1999, "Software"),
            new Book("Clean Code", "Robert C. Martin", "978-0-13-235088-4", utcNow.AddDays(-380), 2008, "Software"),
            new Book("Domain-Driven Design", "Eric Evans", "978-0-321-12521-7", utcNow.AddDays(-360), 2003, "Software"),
            new Book("Refactoring", "Martin Fowler", "978-0-13-475759-9", utcNow.AddDays(-350), 2018, "Software"),
            new Book("Designing Data-Intensive Applications", "Martin Kleppmann", "978-1-449-37332-0", utcNow.AddDays(-300), 2017, "Software"),
            new Book("The Mythical Man-Month", "Frederick P. Brooks Jr.", "978-0-201-83595-3", utcNow.AddDays(-290), 1975, "Software"),
            new Book("Dune", "Frank Herbert", "978-0-441-01359-3", utcNow.AddDays(-250), 1965, "Science Fiction"),
            new Book("The Left Hand of Darkness", "Ursula K. Le Guin", "978-0-441-47812-5", utcNow.AddDays(-240), 1969, "Science Fiction"),
            new Book("Piranesi", "Susanna Clarke", "978-1-63557-563-7", utcNow.AddDays(-120), 2020, "Fantasy"),
            new Book("The Song of Achilles", "Madeline Miller", "978-0-06-206062-4", utcNow.AddDays(-110), 2011, "Historical Fiction"),
            new Book("A Short History of Nearly Everything", "Bill Bryson", "978-0-7679-0818-4", utcNow.AddDays(-95), 2003, "Popular Science"),
            new Book("Thinking, Fast and Slow", "Daniel Kahneman", "978-0-374-53355-7", utcNow.AddDays(-80), 2011, "Psychology")
        };

        var members = new[]
        {
            new Member("Amina Haddad", "amina.haddad@example.com", "MBR-0001", utcNow.AddDays(-500)),
            new Member("Jonas Berg", "jonas.berg@example.com", "MBR-0002", utcNow.AddDays(-320)),
            new Member("Priya Raman", "priya.raman@example.com", "MBR-0003", utcNow.AddDays(-210)),
            new Member("Tomas Novak", "tomas.novak@example.com", "MBR-0004", utcNow.AddDays(-45))
        };

        context.Books.AddRange(books);
        context.Members.AddRange(members);

        const int LoanPeriodDays = 14;

        // Out on loan and still in good time.
        var current = Loan.Start(books[1], members[0], utcNow.AddDays(-3), LoanPeriodDays);

        // Out on loan and well past due - this is what GET /api/loans/overdue is for.
        var overdue = Loan.Start(books[6], members[1], utcNow.AddDays(-40), LoanPeriodDays);

        // Borrowed and brought back, four days late.
        var settled = Loan.Start(books[3], members[2], utcNow.AddDays(-60), LoanPeriodDays);
        settled.Return(utcNow.AddDays(-42));

        context.Loans.AddRange(current, overdue, settled);

        await context.SaveChangesAsync(cancellationToken);
    }
}
