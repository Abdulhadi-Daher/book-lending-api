namespace BookLending.Domain.Enums;

/// <summary>
/// The state of a loan relative to a point in time. Not stored: it is derived from
/// <c>ReturnedAtUtc</c> and <c>DueAtUtc</c> so it can never drift out of sync with them.
/// </summary>
public enum LoanStatus
{
    /// <summary>Out on loan and not yet past its due date.</summary>
    Active = 0,

    /// <summary>Out on loan and past its due date.</summary>
    Overdue = 1,

    /// <summary>Handed back, whether on time or late.</summary>
    Returned = 2
}
