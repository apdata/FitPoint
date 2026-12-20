using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FitPoint.Infrastructure.Persistence;

internal sealed class DateTimeOffsetToUtcTicksConverter() : ValueConverter<DateTimeOffset, long>(
    value => value.UtcTicks,
    ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
