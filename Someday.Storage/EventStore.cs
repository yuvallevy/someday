using Microsoft.Data.Sqlite;
using Someday.Core;

namespace Someday.Storage;

public sealed class EventStore
{
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), // ~/.local/share or ~/Library/Application Support
        "Someday",
        "someday.db");

    private static readonly string[] EventColumns =
    [
        "id", "series_id", "recurrence_id", "canceled", "kind", "name", "description",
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

    public void WriteEvents(IEnumerable<RemoteEvent> events)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        // Remember the ids already stored, then start from an empty calendar.
        var idsByRemoteId = new Dictionary<string, Guid>();
        var overrideIds = new Dictionary<(Guid SeriesId, string RecurrenceId), Guid>();
        using (var select = connection.CreateCommand())
        {
            select.CommandText =
                "SELECT id, remote_id, series_id, recurrence_id FROM events";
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
            delete.CommandText = "DELETE FROM events WHERE 1 = 1";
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
            var rows = EventRowMapper.ToRows(remoteEvent, id,
                (seriesId, recurrenceId) =>
                    overrideIds.TryGetValue((seriesId, recurrenceId), out var existing) ? existing : null);
            foreach (var row in rows) Insert(insert, row);
        }

        transaction.Commit();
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
            Text(row.Id), row.SeriesId is { } seriesId ? Text(seriesId) : null, row.RecurrenceId,
            row.Canceled ? 1 : 0, row.Kind, row.Name, row.Description,
            row.CalendarSystem, row.StartDate, row.EndDate, row.StartLocal, row.StartOffset, row.StartZone,
            row.EndLocal, row.EndOffset, row.EndZone, row.Recurrence, row.RemoteId, row.ETag
        ];
        for (var i = 0; i < values.Length; i++) insert.Parameters[i].Value = values[i] ?? DBNull.Value;
        insert.ExecuteNonQuery();
    }

    // Microsoft.Data.Sqlite stores a Guid as a 16-byte blob by default; text keeps the database readable.
    private static string Text(Guid id) => id.ToString("D");
}
