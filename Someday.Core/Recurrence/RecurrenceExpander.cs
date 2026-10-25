using NodaTime;
using Someday.Core.EventTypes;

namespace Someday.Core.Recurrence;

/// <summary>
/// Turns recurring events into their individual occurrences.
/// </summary>
/// <remarks>
/// Rules are evaluated in their RSCALE calendar, following RFC 5545 §3.3.10 and the RFC 7529 processing order:
/// BYMONTH, SKIP (missing leap month), BYMONTHDAY, SKIP (missing day), BYDAY, BYSETPOS, then COUNT / UNTIL.
/// </remarks>
public static class RecurrenceExpander
{
    // Occurrences are generated in the event's own time zone, while the requested range is in the viewer's.
    // Two days of padding covers the largest possible difference between two UTC offsets (+14:00 vs. -12:00).
    private const int ZonePaddingDays = 2;

    /// <summary>
    /// Returns the occurrences of the given event that might be visible between the given dates.
    /// A one-off event is returned as-is. The returned occurrences are never recurring themselves.
    /// </summary>
    /// <remarks>
    /// Occurrences close to either end of the range may fall just outside it once converted to the viewer's
    /// time zone, so callers should still filter the results.
    /// </remarks>
    public static IEnumerable<IEvent> Expand(IEvent evt, LocalDate fromInclusive, LocalDate toInclusive) => evt switch
    {
        AllDayEvent allDayEvent => Expand(allDayEvent, fromInclusive, toInclusive),
        TimedEvent timedEvent => Expand(timedEvent, fromInclusive, toInclusive),
        _ => [evt]
    };

    /// <summary>
    /// Same as Expand(IEvent, LocalDate, LocalDate), for a known event type.
    /// </summary>
    /// <remarks>UNTIL is handled here, not in ExpandRule.</remarks>
    public static IEnumerable<AllDayEvent> Expand(AllDayEvent primary, LocalDate fromInclusive, LocalDate toInclusive)
    {
        // No recurrence: return the primary event as-is.
        if (primary.Recurrence is not { } recurrence) return [primary];

        // Determine the length of the event and the window of dates to consider.
        var calendar = primary.StartDate.Calendar;
        var lengthInDays = Period.DaysBetween(primary.StartDate, primary.EndDate.WithCalendar(calendar));
        var window = DateWindow.Around(fromInclusive, toInclusive, lengthInDays);

        // Generate the occurrence dates within the window, respecting the recurrence rules.
        var occurrences = OccurrenceDates(recurrence, primary.StartDate, window, IsPastUntil)
            .Select(date => date.WithCalendar(calendar))
            .Select(date => primary with { StartDate = date, EndDate = date.PlusDays(lengthInDays), Recurrence = null });

        var overrides = recurrence.Overrides.Values
            .OfType<AllDayEvent>()
            .Where(evt => window.Overlaps(evt.StartDate, evt.EndDate))
            .Select(evt => evt with { Recurrence = null });

        return occurrences.Concat(overrides);

        // Determines if the given date is past the recurrence's UNTIL limit.
        static bool IsPastUntil(LocalDate date, RecurrenceUntil until) => until switch
        {
            RecurrenceUntil.Date untilDate => date > untilDate.Value.WithCalendar(CalendarSystem.Iso),
            RecurrenceUntil.Moment untilMoment => date > untilMoment.Value.InUtc().Date.WithCalendar(CalendarSystem.Iso),
            _ => throw new ArgumentOutOfRangeException(nameof(until))
        };
    }

    /// <summary>
    /// Same as Expand(IEvent, LocalDate, LocalDate), for a known event type.
    /// </summary>
    /// <remarks>UNTIL is handled here, not in ExpandRule.</remarks>
    public static IEnumerable<TimedEvent> Expand(TimedEvent primary, LocalDate fromInclusive, LocalDate toInclusive)
    {
        // No recurrence: return the primary event as-is.
        if (primary.Recurrence is not { } recurrence) return [primary];

        // Determine the start time, duration, and window of dates to consider for the event.
        var start = primary.StartTime.LocalDateTime;
        var duration = primary.EndTime.ToInstant() - primary.StartTime.ToInstant();
        var window = DateWindow.Around(fromInclusive, toInclusive, (int)Math.Ceiling(duration.TotalDays));

        // Generate the occurrences of the event within the window, respecting the recurrence rules.
        var occurrences = OccurrenceDates(recurrence, start.Date, window, IsPastUntil)
            .Select(StartOn)
            .Select(startTime => primary with
            {
                StartTime = startTime,
                EndTime = (startTime.ToInstant() + duration).InZone(primary.EndTime.Zone, primary.EndTime.Calendar),
                Recurrence = null
            });

        var overrides = recurrence.Overrides.Values
            .OfType<TimedEvent>()
            .Where(evt => window.Overlaps(evt.StartTime.Date, evt.EndTime.Date))
            .Select(evt => evt with { Recurrence = null });

        return occurrences.Concat(overrides);

        // Occurrences keep the primary event's wall-clock time, so a 9:00 meeting stays at 9:00 across DST changes.
        ZonedDateTime StartOn(LocalDate date) =>
            date.WithCalendar(start.Calendar).At(start.TimeOfDay).InZoneLeniently(primary.StartTime.Zone);

        // Determines if the given date is past the recurrence's UNTIL limit for this timed event.
        bool IsPastUntil(LocalDate date, RecurrenceUntil until) => until switch
        {
            RecurrenceUntil.Date untilDate => date > untilDate.Value.WithCalendar(CalendarSystem.Iso),
            RecurrenceUntil.Moment untilMoment => StartOn(date).ToInstant() > untilMoment.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(until))
        };
    }

    /// <summary>
    /// Returns the start dates (in the ISO calendar) of the occurrences in the window that haven't been excluded
    /// or overridden, in order.
    /// </summary>
    private static IEnumerable<LocalDate> OccurrenceDates<TEvent>(
        Recurrence<TEvent> recurrence,
        LocalDate firstDate,  // aww~ :3
        DateWindow dateWindow,
        Func<LocalDate, RecurrenceUntil, bool> isPastUntil)
        where TEvent : class, IEvent
    {
        var set = recurrence.Set;
        var dates = new SortedSet<LocalDate>();

        // The event's own start date is always the first occurrence, even with no rules.
        firstDate = firstDate.WithCalendar(CalendarSystem.Iso);
        if (dateWindow.Contains(firstDate)) dates.Add(firstDate);

        if (set.Rule is { } rule)
        {
            foreach (var date in ExpandRule(rule, firstDate, dateWindow.End))
            {
                if (date > dateWindow.End || rule.Until is { } until && isPastUntil(date, until)) break;
                if (dateWindow.Contains(date)) dates.Add(date);
            }
        }

        foreach (var date in set.ExtraDates.Select(date => date.WithCalendar(CalendarSystem.Iso)))
            if (dateWindow.Contains(date)) dates.Add(date);

        var excluded = set.ExcludedDates
            .Concat(recurrence.Overrides.Keys)
            .Select(date => date.WithCalendar(CalendarSystem.Iso))
            .ToHashSet();
        return dates.Where(date => !excluded.Contains(date));
    }

    /// <summary>
    /// Returns the dates generated by a single rule (in the ISO calendar), in order, starting with
    /// firstDate and respecting COUNT but not UNTIL. Stops once the rule's periods
    /// (years, months, weeks or days) start after stopAfter.
    /// </summary>
    private static IEnumerable<LocalDate> ExpandRule(RecurrenceRule rule, LocalDate firstDate, LocalDate stopAfter)
    {
        rule.Validate();
        var scale = rule.EffectiveScale;

        // The rule is evaluated on the dates as the user reckons them (shifted by the day offset), and the results are
        // shifted back. E.g. with an offset of -1, "1 Ramadan" means the day after Umm al-Qura's 1 Ramadan.
        var start = firstDate.PlusDays(rule.DayOffset).WithCalendar(scale);
        stopAfter = ClampToCalendarRange(stopAfter.PlusDays(rule.DayOffset), scale);
        var remaining = rule.Count ?? int.MaxValue;

        yield return ToIsoDay(start);
        if (--remaining == 0) yield break;

        // SKIP=FORWARD can push a date into the next period, where it may duplicate one generated there.
        var lastDate = start;
        foreach (var (periodStart, candidates) in Periods(rule, start))
        {
            if (periodStart > stopAfter) yield break;
            foreach (var date in ApplySetPositions(rule, candidates))
            {
                if (date <= lastDate) continue;
                yield return ToIsoDay(date);
                lastDate = date;
                if (--remaining == 0) yield break;
            }
        }

        yield break;

        LocalDate ToIsoDay(LocalDate date) => date.WithCalendar(CalendarSystem.Iso).PlusDays(-rule.DayOffset);
    }

    /// <summary>
    /// Converts the date to the given calendar, clamping it to the second-to-last year the calendar supports.
    /// Some calendars only cover a limited range (Umm al-Qura ends in 1600 AH, around 2174 CE), and the year of margin
    /// keeps the period loops from stepping past the end while checking whether to stop.
    /// </summary>
    private static LocalDate ClampToCalendarRange(LocalDate date, CalendarSystem calendar)
    {
        var lastSafeDate = new LocalDate(calendar.MaxYear - 1, 1, 1, calendar);
        var firstDate = new LocalDate(calendar.MinYear, 1, 1, calendar);
        var isoDate = date.WithCalendar(CalendarSystem.Iso);
        if (isoDate > lastSafeDate.WithCalendar(CalendarSystem.Iso)) return lastSafeDate;
        if (isoDate < firstDate.WithCalendar(CalendarSystem.Iso)) return firstDate;
        return date.WithCalendar(calendar);
    }

    /// <summary>
    /// Yields periods for the rule expander to visit, depending on FREQ and INTERVAL,
    /// each with dates that match the rule's BY* constraints (e.g., BYDAY, BYMONTH).
    /// </summary>
    /// <remarks>
    /// Candidates within each period are unsorted and may include dates before the first occurrence of the event.
    /// COUNT is not applied here either. Correcting both of these is ExpandRule's responsibility.
    /// </remarks>
    private static IEnumerable<(LocalDate PeriodStart, IEnumerable<LocalDate> Candidates)> Periods(
        RecurrenceRule rule, LocalDate start)
    {
        var scale = start.Calendar;
        switch (rule.Frequency)
        {
            case Frequency.Yearly:
                for (var year = start.Year; year <= scale.MaxYear; year += rule.Interval)
                    yield return (new LocalDate(year, 1, 1, scale), YearCandidates(rule, start, year));
                yield break;

            case Frequency.Monthly:
                for (var (year, month) = (start.Year, start.Month); year <= scale.MaxYear; (year, month) = AddMonths(scale, year, month, rule.Interval))
                    yield return (new LocalDate(year, month, 1, scale), MonthCandidates(rule, start, year, month));
                yield break;

            case Frequency.Weekly:
                for (var weekStart = start.With(DateAdjusters.PreviousOrSame(rule.WeekStart));; weekStart = weekStart.PlusWeeks(rule.Interval))
                    yield return (weekStart, WeekCandidates(rule, start, weekStart));

            case Frequency.Daily:
                for (var day = start;; day = day.PlusDays(rule.Interval))
                    yield return (day, MatchesMonth(rule, day) && MatchesMonthDay(rule, day) && MatchesDay(rule, day, day, day) ? [day] : []);

            default:
                throw new ArgumentOutOfRangeException(nameof(rule));
        }
    }

    private static IEnumerable<LocalDate> YearCandidates(RecurrenceRule rule, LocalDate start, int year)
    {
        var scale = start.Calendar;
        var months = rule.ByMonth.Count > 0 ? rule.ByMonth : null;

        if (rule.ByMonthDay.Count > 0)
        {
            // BYDAY, if present, only limits. Its ordinals count within the month if BYMONTH is given, else the year.
            return (months ?? AllMonths(scale, year))
                .SelectMany(month => ResolveMonth(scale, year, month, rule.Skip))
                .SelectMany(month => rule.ByMonthDay.SelectMany(day => ResolveDay(scale, year, month, day, rule.Skip)))
                .Where(date => months is null
                    ? MatchesDay(rule, date, YearStart(scale, year), YearEnd(scale, year))
                    : MatchesDay(rule, date, MonthStart(date), MonthEnd(date)));
        }

        if (rule.ByDay.Count > 0)
        {
            if (months is null)
                return DaysBetween(YearStart(scale, year), YearEnd(scale, year))
                    .Where(date => MatchesDay(rule, date, YearStart(scale, year), YearEnd(scale, year)));

            return months
                .SelectMany(month => ResolveMonth(scale, year, month, rule.Skip))
                .SelectMany(month => DaysBetween(new LocalDate(year, month, 1, scale), MonthEnd(new LocalDate(year, month, 1, scale))))
                .Where(date => MatchesDay(rule, date, MonthStart(date), MonthEnd(date)));
        }

        // With no BYMONTHDAY or BYDAY, the day comes from the first occurrence, as does the month if there's no BYMONTH.
        return (months ?? [RScale.MonthOf(start)])
            .SelectMany(month => ResolveMonth(scale, year, month, rule.Skip))
            .SelectMany(month => ResolveDay(scale, year, month, start.Day, rule.Skip));
    }

    private static IEnumerable<LocalDate> MonthCandidates(RecurrenceRule rule, LocalDate start, int year, int month)
    {
        var scale = start.Calendar;
        var monthStart = new LocalDate(year, month, 1, scale);
        if (!MatchesMonth(rule, monthStart)) return [];

        if (rule.ByMonthDay.Count > 0)
            return rule.ByMonthDay
                .SelectMany(day => ResolveDay(scale, year, month, day, rule.Skip))
                .Where(date => MatchesDay(rule, date, MonthStart(date), MonthEnd(date)));

        if (rule.ByDay.Count > 0)
            return DaysBetween(monthStart, MonthEnd(monthStart))
                .Where(date => MatchesDay(rule, date, monthStart, MonthEnd(monthStart)));

        return ResolveDay(scale, year, month, start.Day, rule.Skip);
    }

    private static IEnumerable<LocalDate> WeekCandidates(RecurrenceRule rule, LocalDate start, LocalDate weekStart)
    {
        var week = DaysBetween(weekStart, weekStart.PlusDays(6));
        return rule.ByDay.Count > 0
            ? week.Where(date => MatchesDay(rule, date, weekStart, weekStart) && MatchesMonth(rule, date))
            : week.Where(date => date.DayOfWeek == start.DayOfWeek && MatchesMonth(rule, date));
    }

    /// <summary>
    /// Returns the NodaTime month number of the given RSCALE month, applying SKIP if it doesn't exist this year.
    /// </summary>
    private static IEnumerable<int> ResolveMonth(CalendarSystem scale, int year, RScaleMonth month, SkipMode skip)
    {
        if (RScale.MonthIndex(scale, year, month) is { } index) return [index];

        // Only leap months can be missing. BACKWARD uses the month the leap month follows, FORWARD the next one.
        // The day of the month is kept (RFC 7529 §4.3.3: 8 Adar I becomes 8 Adar in a common year).
        RScaleMonth? adjusted = skip switch
        {
            SkipMode.Backward => new RScaleMonth(month.Number),
            SkipMode.Forward => new RScaleMonth(month.Number + 1),
            _ => null
        };
        return adjusted is { } adjustedMonth && RScale.MonthIndex(scale, year, adjustedMonth) is { } adjustedIndex
            ? [adjustedIndex]
            : [];
    }

    /// <summary>
    /// Returns the date for the given (possibly negative) day of the month, applying SKIP if it doesn't exist.
    /// </summary>
    private static IEnumerable<LocalDate> ResolveDay(CalendarSystem scale, int year, int month, int day, SkipMode skip)
    {
        var daysInMonth = scale.GetDaysInMonth(year, month);
        var dayOfMonth = day > 0 ? day : daysInMonth + day + 1;
        if (dayOfMonth >= 1 && dayOfMonth <= daysInMonth) return [new LocalDate(year, month, dayOfMonth, scale)];

        var first = new LocalDate(year, month, 1, scale);
        var last = new LocalDate(year, month, daysInMonth, scale);
        var isPastEnd = dayOfMonth > daysInMonth;
        return skip switch
        {
            SkipMode.Backward => [isPastEnd ? last : first.PlusDays(-1)],
            SkipMode.Forward => [isPastEnd ? last.PlusDays(1) : first],
            _ => []
        };
    }

    private static IEnumerable<LocalDate> ApplySetPositions(RecurrenceRule rule, IEnumerable<LocalDate> candidates)
    {
        var sorted = candidates.Distinct().Order().ToList();
        if (rule.BySetPos.Count == 0) return sorted;

        return rule.BySetPos
            .Select(position => position > 0 ? position - 1 : sorted.Count + position)
            .Where(index => index >= 0 && index < sorted.Count)
            .Select(index => sorted[index])
            .Distinct()
            .Order();
    }

    private static bool MatchesMonth(RecurrenceRule rule, LocalDate date) =>
        rule.ByMonth.Count == 0 || rule.ByMonth.Contains(RScale.MonthOf(date));

    private static bool MatchesMonthDay(RecurrenceRule rule, LocalDate date)
    {
        if (rule.ByMonthDay.Count == 0) return true;
        var daysInMonth = date.Calendar.GetDaysInMonth(date.Year, date.Month);
        return rule.ByMonthDay.Any(day => day > 0 ? date.Day == day : date.Day == daysInMonth + day + 1);
    }

    /// <summary>
    /// Returns true if the date matches BYDAY. Ordinals (e.g. "-1FR") count weeks from the start or end of the
    /// given scope, which is the month or year being expanded.
    /// </summary>
    private static bool MatchesDay(RecurrenceRule rule, LocalDate date, LocalDate scopeStart, LocalDate scopeEnd) =>
        rule.ByDay.Count == 0 || rule.ByDay.Any(weekday =>
            weekday.Day == date.DayOfWeek && weekday.Ordinal switch
            {
                null => true,
                > 0 and var n => Period.DaysBetween(scopeStart, date) / 7 + 1 == n,
                var n => Period.DaysBetween(date, scopeEnd) / 7 + 1 == -n
            });

    private static IEnumerable<RScaleMonth> AllMonths(CalendarSystem scale, int year) =>
        Enumerable.Range(1, scale.GetMonthsInYear(year)).Select(month => RScale.MonthOf(new LocalDate(year, month, 1, scale)));

    private static (int Year, int Month) AddMonths(CalendarSystem scale, int year, int month, int count)
    {
        // Count months one by one: years in some calendars (e.g. Hebrew) don't all have the same number of months.
        for (var i = 0; i < count; i++)
        {
            if (++month > scale.GetMonthsInYear(year)) (year, month) = (year + 1, 1);
        }
        return (year, month);
    }

    private static IEnumerable<LocalDate> DaysBetween(LocalDate firstInclusive, LocalDate lastInclusive)
    {
        for (var date = firstInclusive; date <= lastInclusive; date = date.PlusDays(1))
            yield return date;
    }

    private static LocalDate YearStart(CalendarSystem scale, int year) => new(year, 1, 1, scale);

    private static LocalDate YearEnd(CalendarSystem scale, int year) =>
        MonthEnd(new LocalDate(year, scale.GetMonthsInYear(year), 1, scale));

    private static LocalDate MonthStart(LocalDate date) => new(date.Year, date.Month, 1, date.Calendar);

    private static LocalDate MonthEnd(LocalDate date) =>
        new(date.Year, date.Month, date.Calendar.GetDaysInMonth(date.Year, date.Month), date.Calendar);

    /// <summary>
    /// The range of ISO dates occurrences may start on and still overlap the requested range.
    /// Note that ISO here refers to the ISO calendar system (equivalent to the Gregorian calendar),
    /// not the ISO date format.
    /// </summary>
    private readonly record struct DateWindow(LocalDate Start, LocalDate End)
    {
        public static DateWindow Around(LocalDate fromInclusive, LocalDate toInclusive, int eventLengthInDays) => new(
            fromInclusive.WithCalendar(CalendarSystem.Iso).PlusDays(-eventLengthInDays - ZonePaddingDays),
            toInclusive.WithCalendar(CalendarSystem.Iso).PlusDays(ZonePaddingDays));

        public bool Contains(LocalDate isoDate) => isoDate >= Start && isoDate <= End;

        public bool Overlaps(LocalDate eventStart, LocalDate eventEnd) =>
            eventStart.WithCalendar(CalendarSystem.Iso) <= End &&
            eventEnd.WithCalendar(CalendarSystem.Iso) >= Start;
    }
}
