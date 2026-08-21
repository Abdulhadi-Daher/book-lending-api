using BookLending.Domain.Entities;

namespace BookLending.Tests.Support;

/// <summary>
/// Entities with sensible defaults, so each test only has to state the part it cares about.
/// </summary>
public static class TestData
{
    /// <summary>An arbitrary but fixed "now", so every test starts from the same instant.</summary>
    public static readonly DateTime Now = new(2025, 8, 1, 12, 0, 0, DateTimeKind.Utc);

    public static Book Book(
        string title = "Clean Code",
        string author = "Robert C. Martin",
        string isbn = "978-0-13-235088-4",
        DateTime? addedAtUtc = null) =>
        new(title, author, isbn, addedAtUtc ?? Now.AddYears(-1), 2008, "Software");

    public static Member Member(
        string fullName = "Amina Haddad",
        string email = "amina.haddad@example.com",
        string membershipNumber = "MBR-0001",
        DateTime? joinedAtUtc = null) =>
        new(fullName, email, membershipNumber, joinedAtUtc ?? Now.AddYears(-2));

    /// <summary>A loan that started <paramref name="daysAgo"/> days before <see cref="Now"/>.</summary>
    public static Loan Loan(int daysAgo = 0, int loanPeriodDays = 14, Book? book = null, Member? member = null) =>
        BookLending.Domain.Entities.Loan.Start(book ?? Book(), member ?? Member(), Now.AddDays(-daysAgo), loanPeriodDays);
}
