using NodaTime;

namespace Someday.Core.View;

public record AllDayDaySpanItem(
    string Name,
    string Description,
    LocalDate StartDate,
    LocalDate EndDate
) : IDaySpanItem;