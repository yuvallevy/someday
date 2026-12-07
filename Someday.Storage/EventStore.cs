using Microsoft.Data.Sqlite;
using Someday.Core;
using Someday.Core.EventTypes;

namespace Someday.Storage;

public sealed class EventStore
{
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), // ~/.local/share or ~/Library/Application Support
        "Someday",
        "someday.db");

    private static readonly string[] EventColumns =
    [
        "id", "calendar_id", "series_id", "recurrence_id", "canceled", "kind", "name", "description",
        "calendar_system", "start_date", "end_date", "start_local", "start_offset", "start_zone",
        "end_local", "end_offset", "end_zone", "recurrence", "remote_id", "etag"
    ];

    private readonly string _connectionString;

    public EventStore(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (directory is not null) Directory.CreateDirectory(directory);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        }.ToString();

        using var connection = Open();
        Schema.Migrate(connection);
    }

    /// <summary>
    /// Returns the id of the calendar with the given provider identity, creating it if it isn't stored yet.
    /// </summary>
    public Guid GetOrCreateCalendar(string provider, string? account, string? remoteId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using var select = connection.CreateCommand();
        select.CommandText =
            "SELECT id FROM calendars WHERE provider = $provider AND account IS $account AND remote_id IS $remoteId";
        select.Parameters.AddWithValue("$provider", provider);
        select.Parameters.AddWithValue("$account", (object?)account ?? DBNull.Value);
        select.Parameters.AddWithValue("$remoteId", (object?)remoteId ?? DBNull.Value);
        if (select.ExecuteScalar() is string existing) return Guid.Parse(existing);

        var id = Guid.CreateVersion7();
        using var insert = connection.CreateCommand();
        insert.CommandText =
            "INSERT INTO calendars (id, provider, account, remote_id) VALUES ($id, $provider, $account, $remoteId)";
        insert.Parameters.AddWithValue("$id", Text(id));
        insert.Parameters.AddWithValue("$provider", provider);
        insert.Parameters.AddWithValue("$account", (object?)account ?? DBNull.Value);
        insert.Parameters.AddWithValue("$remoteId", (object?)remoteId ?? DBNull.Value);
        insert.ExecuteNonQuery();

        transaction.Commit();
        return id;
    }

    /// <summary>
    /// Replaces every event in the calendar with the given ones, in one transaction.
    /// </summary>
    /// <remarks>
    /// Someday event IDs should stay the same across replacements.
    /// If an event's remote ID is already stored, its Someday ID similarly stays intact;
    /// an override keeps its ID as long as its series and original date are the same.
    /// New events are stored under their own ID, which is similarly kept stable.
    /// Events no longer present are deleted along with their overrides.
    /// No local editing yet; once that is implemented, unsent local changes must be kept here instead of replaced.
    /// </remarks>
    public void WriteEvents(Guid calendarId, IEnumerable<RemoteEvent> events)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        // Remember the ids already stored, then start from an empty calendar.
        var idsByRemoteId = new Dictionary<string, Guid>();
        var overrideIds = new Dictionary<(Guid SeriesId, string RecurrenceId), Guid>();
        using (var select = connection.CreateCommand())
        {
            select.CommandText =
                "SELECT id, remote_id, series_id, recurrence_id FROM events WHERE calendar_id = $calendarId";
            select.Parameters.AddWithValue("$calendarId", Text(calendarId));
            using var reader = select.ExecuteReader();
            while (reader.Read())
            {
                var id = Guid.Parse(reader.GetString(0));

                if (!reader.IsDBNull(1))
                {
                    var remoteId = reader.GetString(1);
                    idsByRemoteId[remoteId] = id;
                }

                if (!reader.IsDBNull(2))
                {
                    var seriesId = Guid.Parse(reader.GetString(2));
                    var recurrenceId = reader.GetString(3);
                    overrideIds[(seriesId, recurrenceId)] = id;
                }
            }
        }

        using (var delete = connection.CreateCommand())
        {
            delete.CommandText = "DELETE FROM events WHERE calendar_id = $calendarId";
            delete.Parameters.AddWithValue("$calendarId", Text(calendarId));
            delete.ExecuteNonQuery();
        }

        using var insert = connection.CreateCommand();
        insert.CommandText =
            $"INSERT INTO events ({string.Join(", ", EventColumns)}) " +
            $"VALUES ({string.Join(", ", EventColumns.Select(column => "$" + column))})";
        foreach (var column in EventColumns) insert.Parameters.Add(new SqliteParameter { ParameterName = "$" + column });
        insert.Prepare();

        foreach (var remoteEvent in events)
        {
            var id = idsByRemoteId.GetValueOrDefault(remoteEvent.RemoteId, remoteEvent.Event.Id);
            var rows = EventRowMapper.ToRows(remoteEvent, id, calendarId,
                (seriesId, recurrenceId) =>
                    overrideIds.TryGetValue((seriesId, recurrenceId), out var existing) ? existing : null);
            foreach (var row in rows) Insert(insert, row);
        }

        transaction.Commit();
    }

    /// <summary>
    /// Returns every stored event, with recurring events as series and overrides.
    /// </summary>
    public IReadOnlyList<IEvent> LoadAll()
    {
        using var connection = Open();
        using var select = connection.CreateCommand();
        select.CommandText = $"SELECT {string.Join(", ", EventColumns)} FROM events";
        using var reader = select.ExecuteReader();

        var rows = new List<EventRow>();
        while (reader.Read()) rows.Add(ReadRow(reader));
        return EventRowMapper.FromRows(rows);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static void Insert(SqliteCommand insert, EventRow row)
    {
        object?[] values =
        [
            Text(row.Id), Text(row.CalendarId), row.SeriesId is { } seriesId ? Text(seriesId) : null, row.RecurrenceId,
            row.Canceled ? 1 : 0, row.Kind, row.Name, row.Description,
            row.CalendarSystem, row.StartDate, row.EndDate, row.StartLocal, row.StartOffset, row.StartZone,
            row.EndLocal, row.EndOffset, row.EndZone, row.Recurrence, row.RemoteId, row.ETag
        ];
        for (var i = 0; i < values.Length; i++) insert.Parameters[i].Value = values[i] ?? DBNull.Value;
        insert.ExecuteNonQuery();
    }

    private static EventRow ReadRow(SqliteDataReader reader)
    {
        // Columns are in EventColumns order.
        string? Get(int index) => reader.IsDBNull(index) ? null : reader.GetString(index);
        return new EventRow
        {
            Id = Guid.Parse(reader.GetString(0)),
            CalendarId = Guid.Parse(reader.GetString(1)),
            SeriesId = Get(2) is { } seriesId ? Guid.Parse(seriesId) : null,
            RecurrenceId = Get(3),
            Canceled = reader.GetInt64(4) != 0,
            Kind = reader.GetString(5),
            Name = Get(6),
            Description = Get(7),
            CalendarSystem = reader.GetString(8),
            StartDate = Get(9),
            EndDate = Get(10),
            StartLocal = Get(11),
            StartOffset = Get(12),
            StartZone = Get(13),
            EndLocal = Get(14),
            EndOffset = Get(15),
            EndZone = Get(16),
            Recurrence = Get(17),
            RemoteId = Get(18),
            ETag = Get(19)
        };
    }

    // Microsoft.Data.Sqlite stores a Guid as a 16-byte blob by default; text keeps the database readable.
    private static string Text(Guid id) => id.ToString("D");
}
