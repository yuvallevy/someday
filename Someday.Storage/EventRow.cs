namespace Someday.Storage;

/// <summary>
/// One row of the events table, with every value in its stored text form.
/// </summary>
/// <remarks>
/// A row is one of the following:
/// * a one-off event
/// * the first occurrence of a series (`Recurrence` field is set), or
/// * an override of one occurrence of a series (`SeriesId` and `RecurrenceId` are set).
/// A canceled override has only its identity, Kind, and CalendarSystem.
/// All-day events use StartDate and EndDate; timed events use the StartLocal, StartOffset, StartZone group and its
/// End counterpart.
/// All dates in a row, including RecurrenceId, are in the row's CalendarSystem.
/// </remarks>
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
