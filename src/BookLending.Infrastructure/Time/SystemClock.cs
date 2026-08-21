using BookLending.Application.Abstractions;

namespace BookLending.Infrastructure.Time;

/// <summary>The real clock. Registered as a singleton; tests substitute their own.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
