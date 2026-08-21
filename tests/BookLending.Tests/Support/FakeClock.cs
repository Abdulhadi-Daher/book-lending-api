using BookLending.Application.Abstractions;

namespace BookLending.Tests.Support;

/// <summary>
/// A clock the test moves by hand. Overdue arithmetic is most of what is worth testing here, and
/// none of it is testable if "now" is whatever the wall clock happens to say.
/// </summary>
public sealed class FakeClock : IClock
{
    public FakeClock(DateTime utcNow) => UtcNow = utcNow;

    public DateTime UtcNow { get; private set; }

    /// <summary>Moves the clock forward, so a test can watch a loan become overdue.</summary>
    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}
