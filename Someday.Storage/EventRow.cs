namespace Someday.Storage;

internal sealed record EventRow
{
    public const string TimedKind = "timed";
    public const string AllDayKind = "all_day";

    public required Guid Id { get; init; }
    public required Guid CalendarId { get; init; }
    public Guid? SeriesId { get; init; }
    public string? RecurrenceId { get; init; }
    public bool Canceled { get; init; }
    public required string Kind { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public required string CalendarSystem { get; init; }
    public string? StartDate { get; init; }
    public string? EndDate { get; init; }
    public string? StartLocal { get; init; }
    public string? EndLocal { get; init; }
    public string? StartOffset { get; init; }
    public string? EndOffset { get; init; }
    public string? StartZone { get; init; }
    public string? EndZone { get; init; }
    public string? Recurrence { get; init; }
    public string? RemoteId { get; init; }
    public string? ETag { get; init; }
}
