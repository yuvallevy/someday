using Google.Apis.Calendar.v3.Data;
using NodaTime;
using NodaTime.Text;
using Someday.Core;
using Someday.Core.EventTypes;
using Someday.Core.Recurrence;

namespace Someday.Sync;

/// <summary>
/// Converts Google Calendar events, as returned by Events.List with singleEvents=false, into Someday events.
/// </summary>
/// <remarks>
/// <para>
/// Google Calendar distinguishes "series" and "instances":
/// A "series" is a recurring event with its recurrence rules defined in the "recurrence" field.
/// An "instance" is a single occurrence of a series that points back to its series through "recurringEventId".
/// An instance may have been edited or canceled, differing from the original series occurrence,
/// and includes an `originalStartTime` field indicating the occurrence it replaces.
/// </para>
/// <para>
/// There may be series Someday cannot represent with its currently existing structures.
/// These are left out and reported in UnsupportedSeriesIds, so the caller can handle them separately,
/// using Google's own expansion of the series if needed.
/// </para>
/// </remarks>
internal static class GoogleEventMapper
{
    // Canceled events have this status - this is how Google Calendar indicates them
    private const string Canceled = "cancelled";

    private static readonly LocalDatePattern IsoDate = LocalDatePattern.Iso;

    /// <summary>
    /// The mapped events, each with the id and ETag of the Google event it came from, plus the ids of series that
    /// could not be mapped.
    /// </summary>
    public sealed record Result(IReadOnlyList<RemoteEvent> Events, IReadOnlyList<string> UnsupportedSeriesIds);

    public static Result Map(IEnumerable<Event> googleEvents)
    {
        var allEvents = googleEvents.ToList();
        var seriesIds = allEvents.Where(IsSeries).Select(googleEvent => googleEvent.Id).ToHashSet();
        var instancesBySeriesId = allEvents
            .Where(googleEvent => googleEvent.RecurringEventId is not null)
            .ToLookup(googleEvent => googleEvent.RecurringEventId);

        var events = new List<RemoteEvent>();
        var unsupportedSeriesIds = new List<string>();
        foreach (var googleEvent in allEvents)
        {
            if (IsSeries(googleEvent))
            {
                if (googleEvent.Status == Canceled) continue;
                try
                {
                    events.AddRange(MapSeries(googleEvent, instancesBySeriesId[googleEvent.Id]));
                }
                catch (Exception exception) when (exception is NotSupportedException or FormatException)
                {
                    unsupportedSeriesIds.Add(googleEvent.Id);
                }
            }
            // Instances of a series in the results were handled with their series.
            // Instances whose series wasn't returned stand alone. A whole-calendar fetch always includes the series,
            // but the mapper doesn't assume its input is a whole calendar.
            else if (googleEvent.RecurringEventId is not { } seriesId || !seriesIds.Contains(seriesId))
            {
                if (MapStandalone(googleEvent) is { } remoteEvent) events.Add(remoteEvent);
            }
        }

        return new Result(events, unsupportedSeriesIds);
    }

    /// <summary>
    /// Maps an event on its own, ignoring any recurrence. Returns null for canceled or malformed events.
    /// </summary>
    private static IEvent? MapSingleEvent(Event googleEvent) =>
        googleEvent.Status switch
        {
            Canceled => null,
            _ => googleEvent.Start?.Date is not null ? ToAllDayEvent(googleEvent) : ToTimedEvent(googleEvent)
        };

    /// <summary>
    /// Maps an event on its own, ignoring any recurrence, together with its Google id and ETag.
    /// Returns null for canceled or malformed events.
    /// </summary>
    public static RemoteEvent? MapStandalone(Event googleEvent) =>
        MapSingleEvent(googleEvent) is { } somedayEvent ? ToRemote(googleEvent, somedayEvent) : null;

    private static RemoteEvent ToRemote(Event googleEvent, IEvent somedayEvent) =>
        new(googleEvent.Id, googleEvent.ETag, somedayEvent);

    private static bool IsSeries(Event googleEvent) => googleEvent.Recurrence is { Count: > 0 };

    /// <summary>
    /// Maps a series to a recurring Someday event, with its instances as overrides.
    /// Also returns any instances that can't be overrides because they changed between all-day and timed;
    /// those stand alone, and the occurrence they replace is canceled.
    /// </summary>
    private static IEnumerable<RemoteEvent> MapSeries(Event series, IEnumerable<Event> instances)
    {
        switch (MapSingleEvent(series))
        {
            case AllDayEvent primary:
            {
                var set = RecurrenceLineParser.ParseForAllDayEvent(series.Recurrence);
                var (overrides, standalone) = MapInstances<AllDayEvent>(instances, zone: null);
                return [ToRemote(series, primary with { Recurrence = new Recurrence<AllDayEvent>(set, overrides) }), .. standalone];
            }
            case TimedEvent primary:
            {
                var set = RecurrenceLineParser.ParseForTimedEvent(series.Recurrence, primary.StartTime);
                var (overrides, standalone) = MapInstances<TimedEvent>(instances, primary.StartTime.Zone);
                return [ToRemote(series, primary with { Recurrence = new Recurrence<TimedEvent>(set, overrides) }), .. standalone];
            }
            default:
                throw new FormatException($"Recurring event '{series.Id}' has no usable start and end.");
        }
    }

    private static (Dictionary<LocalDate, TEvent?> Overrides, List<RemoteEvent> Standalone) MapInstances<TEvent>(
        IEnumerable<Event> instances, DateTimeZone? zone)
        where TEvent : class, IEvent
    {
        var overrides = new Dictionary<LocalDate, TEvent?>();
        var standalone = new List<RemoteEvent>();
        foreach (var instance in instances)
        {
            var originalDate = OriginalDate(instance, zone);
            var somedayEvent = MapSingleEvent(instance);
            overrides[originalDate] = somedayEvent as TEvent; // Null for canceled instances
            if (somedayEvent is not null and not TEvent) standalone.Add(ToRemote(instance, somedayEvent));
        }
        return (overrides, standalone);
    }

    /// <summary>
    /// Returns the date the instance's occurrence would have started on without its edits, which is the key
    /// RecurrenceExpander uses for overrides. For timed series, that's the date in the series' time zone.
    /// </summary>
    private static LocalDate OriginalDate(Event instance, DateTimeZone? zone)
    {
        var originalStart = instance.OriginalStartTime
            ?? throw new FormatException($"Instance '{instance.Id}' has no originalStartTime.");

        if (originalStart.Date is { } date) return IsoDate.Parse(date).GetValueOrThrow();
        if (originalStart.DateTimeDateTimeOffset is { } dateTime)
            return Instant.FromDateTimeOffset(dateTime).InZone(zone ?? DateTimeZone.Utc).Date;
        throw new FormatException($"Instance '{instance.Id}' has an empty originalStartTime.");
    }

    private static TimedEvent? ToTimedEvent(Event googleEvent)
    {
        if (googleEvent.Start?.DateTimeDateTimeOffset is not { } startOffset ||
            googleEvent.End?.DateTimeDateTimeOffset is not { } endOffset) return null;

        return new TimedEvent(
            googleEvent.Summary,
            googleEvent.Description,
            Instant.FromDateTimeOffset(startOffset).InZone(ZoneFromIanaId(googleEvent.Start.TimeZone) ?? DateTimeZone.Utc),
            Instant.FromDateTimeOffset(endOffset).InZone(ZoneFromIanaId(googleEvent.End.TimeZone) ?? DateTimeZone.Utc));
    }

    private static AllDayEvent ToAllDayEvent(Event googleEvent)
    {
        var startDate = IsoDate.Parse(googleEvent.Start.Date).Value;
        var endDate = IsoDate.Parse(googleEvent.End.Date).Value.PlusDays(-1); // Google's end date is exclusive
        return new AllDayEvent(googleEvent.Summary, googleEvent.Description, startDate, endDate);
    }

    private static DateTimeZone? ZoneFromIanaId(string? ianaId) =>
        ianaId is null ? null : DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId);
}
