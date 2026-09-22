using NodaTime;

namespace Someday.Core.View;

public record TimedDaySpanItem(
    string Name,
    string Description,
    LocalTime StartTime,
    LocalTime EndTime
) : IDaySpanItem;