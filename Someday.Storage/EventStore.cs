using Microsoft.Data.Sqlite;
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
        "id", "canceled", "kind", "name", "description"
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
        Schema.SetUp(connection);
    }

    public void WriteEvents(IEnumerable<IEvent> events)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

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

        foreach (var evt in events)
        {
            var row = EventRowMapper.ToRow(evt);
            Insert(insert, row);
            Console.WriteLine($"Inserted event row {row.Id}");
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
            row.Id.ToString("D"), row.Canceled ? 1 : 0, row.Kind, row.Name, row.Description
        ];
        for (var i = 0; i < values.Length; i++) insert.Parameters[i].Value = values[i] ?? DBNull.Value;
        insert.ExecuteNonQuery();
    }
}
