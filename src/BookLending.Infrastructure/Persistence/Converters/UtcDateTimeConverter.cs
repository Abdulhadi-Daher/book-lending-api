using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BookLending.Infrastructure.Persistence.Converters;

/// <summary>
/// SQL Server's datetime2 does not store an offset, so values come back with
/// <see cref="DateTimeKind.Unspecified"/> and serialise without the trailing "Z". Everything in
/// this domain is stored in UTC, so this converter re-attaches that fact on the way out.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            toDatabase => toDatabase.Kind == DateTimeKind.Local ? toDatabase.ToUniversalTime() : toDatabase,
            fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc))
    {
    }
}
