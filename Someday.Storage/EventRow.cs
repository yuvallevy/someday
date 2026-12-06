namespace Someday.Storage;

internal sealed record EventRow
{
    public const string TimedKind = "timed";
    public const string AllDayKind = "all_day";

    public required Guid Id { get; init; }
    public bool Canceled { get; init; }
    public required string Kind { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
}
