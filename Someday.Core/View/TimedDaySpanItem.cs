using NodaTime;

namespace Someday.Core.View;

public record TimedDaySpanItem(
    string Name,
    string Description,
    LocalDateTime EventStartTime,
    LocalDateTime EventEndTime,
    LocalDate SpanDate,
    LocalTime SpanStartTime,
    LocalTime SpanEndTime
) : IDaySpanItem;
