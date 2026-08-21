using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using BookLending.Domain.Exceptions;

namespace BookLending.Infrastructure.Persistence;

/// <summary>
/// Turns a unique index violation back into the rule it was protecting.
///
/// <para>The services check these rules before saving, which handles every ordinary case with a
/// decent error message. The indexes exist for the case the checks cannot cover: two requests
/// arriving close enough together that both pass their checks before either saves. When that
/// happens the loser gets a SQL error, and this translates it into the same domain exception the
/// check would have thrown, so the API answers identically either way.</para>
///
/// <para>Knowing that 2601 and 2627 mean "duplicate key" is SQL Server knowledge, so it stays in
/// the persistence layer rather than leaking up into the API.</para>
/// </summary>
internal static class UniqueIndexViolationTranslator
{
    private const int DuplicateKeyRow = 2601;
    private const int DuplicateKeyConstraint = 2627;

    private static readonly (string IndexName, string Code, string Message)[] KnownIndexes =
    [
        ("UX_Loans_ActiveBook", DomainErrorCodes.BookAlreadyOnLoan,
            "That book was borrowed by somebody else a moment ago and is no longer available."),
        ("UX_Books_Isbn", DomainErrorCodes.DuplicateIsbn,
            "Another book is already catalogued under that ISBN."),
        ("UX_Members_Email", DomainErrorCodes.DuplicateEmail,
            "A member is already registered with that email address."),
        ("UX_Members_MembershipNumber", DomainErrorCodes.DuplicateEmail,
            "That membership number has already been issued.")
    ];

    /// <summary>
    /// The domain exception this failure stands for, or null if it is not a unique index violation
    /// this application knows about.
    /// </summary>
    public static BusinessRuleViolationException? Translate(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException { Number: DuplicateKeyRow or DuplicateKeyConstraint } sql)
        {
            return null;
        }

        foreach (var (indexName, code, message) in KnownIndexes)
        {
            if (sql.Message.Contains(indexName, StringComparison.Ordinal))
            {
                return new BusinessRuleViolationException(code, message);
            }
        }

        return null;
    }
}
