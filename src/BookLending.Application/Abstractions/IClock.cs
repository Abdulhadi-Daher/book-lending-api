namespace BookLending.Application.Abstractions;

/// <summary>
/// The current time, behind an interface. Overdue calculations are the heart of this domain, and
/// they are only testable if "now" is something the test can decide.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
