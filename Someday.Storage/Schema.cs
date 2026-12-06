using Microsoft.Data.Sqlite;

namespace Someday.Storage;

internal static class Schema
{
    public static void SetUp(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.CommandText = """
                              CREATE TABLE events (
                                  id              TEXT PRIMARY KEY,
                                  canceled        INTEGER NOT NULL DEFAULT 0,
                                  kind            TEXT NOT NULL CHECK (kind IN ('timed', 'all_day')),
                                  name            TEXT,
                                  description     TEXT
                              );
                              """;
        command.ExecuteNonQuery();

        transaction.Commit();
    }
}
