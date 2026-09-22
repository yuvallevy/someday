using NodaTime;

namespace Someday.Core.View;

public record TimedDaySpanItem(
    string Name,
    string Description,
    LocalDate Date,
    LocalTime StartTime,
    LocalTime EndTime
) : IDaySpanItem;