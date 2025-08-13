using P1.Application.Abstractions;

namespace P1.Infrastructure.Time;

/// <summary>The real clock. Registered as a singleton; tests substitute their own.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
