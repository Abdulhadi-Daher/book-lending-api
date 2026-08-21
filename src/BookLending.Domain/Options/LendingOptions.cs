namespace BookLending.Domain.Options;

/// <summary>
/// The lending policy: how long a book may be kept, how many books a member may hold at once,
/// and how many times a loan may be extended. Bound from configuration at startup so the
/// library can change its rules without a recompile.
/// </summary>
public sealed class LendingOptions
{
    /// <summary>Configuration section these options are bound from.</summary>
    public const string SectionName = "Lending";

    /// <summary>How many books a single member may have out at the same time.</summary>
    public int MaxActiveLoansPerMember { get; set; } = 5;

    /// <summary>How many days a book may be kept before it becomes overdue.</summary>
    public int LoanPeriodDays { get; set; } = 14;

    /// <summary>How many times a single loan may be extended before the book must come back.</summary>
    public int MaxRenewals { get; set; } = 2;
}
