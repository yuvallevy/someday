using Microsoft.Data.Sqlite;

namespace Someday.Storage;

/// <summary>
/// The database schema, as an ordered list of migrations.
/// The database's user_version records how many have been applied; opening the store applies the rest.
/// </summary>
internal static class Schema
{
    // APPEND-ONLY! Change the schema by adding a new migration at the end
    private static readonly string[] Migrations =
    [
        // 1: calendars and events.
        """
        CREATE TABLE calendars (
            id        TEXT PRIMARY KEY,
            provider  TEXT NOT NULL,  -- 'local', 'google', ...
            account   TEXT,           -- The provider account; null for local calendars
            remote_id TEXT            -- The provider's id for the calendar; null for local calendars
        );
        -- A provider calendar is stored once. NULLs are distinct in SQLite unique indexes, hence ifnull.
        CREATE UNIQUE INDEX calendars_remote ON calendars (provider, ifnull(account, ''), remote_id)
            WHERE remote_id IS NOT NULL;

        CREATE TABLE events (
            id              TEXT PRIMARY KEY,
            calendar_id     TEXT NOT NULL REFERENCES calendars (id) ON DELETE CASCADE,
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
            -- The provider's id and version; null for local events and for overrides
            remote_id       TEXT,
            etag            TEXT,
            CHECK ((series_id IS NULL) = (recurrence_id IS NULL))
        );
        CREATE INDEX events_calendar ON events (calendar_id);
        CREATE UNIQUE INDEX events_remote ON events (calendar_id, remote_id) WHERE remote_id IS NOT NULL;
        CREATE UNIQUE INDEX events_override ON events (series_id, recurrence_id) WHERE series_id IS NOT NULL;
        """
    ];

    internal static int CurrentVersion => Migrations.Length;

    /// <summary>
    /// Brings the database up to CurrentVersion, in one transaction.
    /// Throws if the database was written by a newer version of Someday.
    /// </summary>
    public static void Migrate(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();

        using var read = connection.CreateCommand();
        read.CommandText = "PRAGMA user_version";
        var version = Convert.ToInt32(read.ExecuteScalar());
        if (version > CurrentVersion)
            throw new InvalidOperationException(
                $"The database is at schema version {version}, newer than this version of Someday supports ({CurrentVersion}).");
        if (version == CurrentVersion) return;

        foreach (var migration in Migrations.Skip(version))
        {
            using var command = connection.CreateCommand();
            command.CommandText = migration;
            command.ExecuteNonQuery();
        }

        using var write = connection.CreateCommand();
        // PRAGMA doesn't take parameters; the value is an int, so this can't inject anything.
        write.CommandText = $"PRAGMA user_version = {CurrentVersion}";
        write.ExecuteNonQuery();

        transaction.Commit();
    }
}
