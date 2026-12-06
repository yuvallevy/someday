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
                                  -- Set on overrides: the series, and the original date of the occurrence replaced
                                  series_id       TEXT REFERENCES events (id) ON DELETE CASCADE,
                                  recurrence_id   TEXT,
                                  canceled        INTEGER NOT NULL DEFAULT 0,
                                  kind            TEXT NOT NULL CHECK (kind IN ('timed', 'all_day')),
                                  name            TEXT,
                                  description     TEXT,
                                  -- RSCALE name of the calendar system every date in this row is written in
                                  calendar_system TEXT NOT NULL,
                                  -- All-day events
                                  start_date      TEXT,
                                  end_date        TEXT,
                                  -- Timed events: wall-clock date-time, its UTC offset when stored, and its time zone
                                  start_local     TEXT,
                                  start_offset    TEXT,
                                  start_zone      TEXT,
                                  end_local       TEXT,
                                  end_offset      TEXT,
                                  end_zone        TEXT,
                                  -- iCalendar RRULE, RDATE, and EXDATE lines, newline-separated
                                  recurrence      TEXT,
                                  CHECK ((series_id IS NULL) = (recurrence_id IS NULL))
                              );
                              CREATE UNIQUE INDEX events_override ON events (series_id, recurrence_id) WHERE series_id IS NOT NULL;
                              """;
        command.ExecuteNonQuery();

        transaction.Commit();
    }
}
