using System.Globalization;
using Microsoft.Data.Sqlite;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Launch history in a SQLite database. Keeps the newest <see cref="MaxRows"/> records.</summary>
public sealed class SqliteLaunchHistoryStore : ILaunchHistoryStore
{
    public const int MaxRows = 2000;

    private const string Schema = """
        CREATE TABLE IF NOT EXISTS launches (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            task_id TEXT NOT NULL,
            task_name TEXT NOT NULL,
            trigger_kind TEXT NOT NULL,
            session_id INTEGER NOT NULL,
            logon_time TEXT NOT NULL,
            scheduled_time TEXT NOT NULL,
            started_time TEXT NULL,
            ready_time TEXT NULL,
            process_id INTEGER NULL,
            succeeded INTEGER NOT NULL,
            error_message TEXT NULL);
        """;

    private const string InsertSql = """
        INSERT INTO launches (task_id, task_name, trigger_kind, session_id, logon_time, scheduled_time,
                              started_time, ready_time, process_id, succeeded, error_message)
        VALUES ($taskId, $taskName, $trigger, $sessionId, $logon, $scheduled, $started, $ready, $pid, $ok, $error);
        SELECT last_insert_rowid();
        """;

    private const string PruneSql = "DELETE FROM launches WHERE id <= (SELECT MAX(id) FROM launches) - $max;";

    private const string SelectRecentSql = """
        SELECT id, task_id, task_name, trigger_kind, session_id, logon_time, scheduled_time,
               started_time, ready_time, process_id, succeeded, error_message
        FROM launches ORDER BY id DESC LIMIT $count;
        """;

    private readonly string _connectionString;

    public SqliteLaunchHistoryStore(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString();
        using var connection = Open();
        Execute(connection, Schema);
    }

    public LaunchRecord Add(LaunchRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        using var connection = Open();
        using var insert = connection.CreateCommand();
        insert.CommandText = InsertSql;
        BindRecord(insert, record);
        var id = Convert.ToInt64(insert.ExecuteScalar(), CultureInfo.InvariantCulture);

        using var prune = connection.CreateCommand();
        prune.CommandText = PruneSql;
        prune.Parameters.AddWithValue("$max", MaxRows);
        prune.ExecuteNonQuery();
        return record with { Id = id };
    }

    public IReadOnlyList<LaunchRecord> GetRecent(int maxCount)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectRecentSql;
        command.Parameters.AddWithValue("$count", Math.Clamp(maxCount, 1, MaxRows));
        using var reader = command.ExecuteReader();
        var records = new List<LaunchRecord>();
        while (reader.Read())
        {
            records.Add(ReadRecord(reader));
        }

        return records;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void BindRecord(SqliteCommand command, LaunchRecord record)
    {
        command.Parameters.AddWithValue("$taskId", record.TaskId.ToString());
        command.Parameters.AddWithValue("$taskName", record.TaskName);
        command.Parameters.AddWithValue("$trigger", record.Trigger.ToString());
        command.Parameters.AddWithValue("$sessionId", record.SessionId);
        command.Parameters.AddWithValue("$logon", Format(record.LogonTime));
        command.Parameters.AddWithValue("$scheduled", Format(record.ScheduledTime));
        command.Parameters.AddWithValue("$started", (object?)FormatOptional(record.StartedTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$ready", (object?)FormatOptional(record.ReadyTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$pid", (object?)record.ProcessId ?? DBNull.Value);
        command.Parameters.AddWithValue("$ok", record.Succeeded ? 1 : 0);
        command.Parameters.AddWithValue("$error", (object?)record.ErrorMessage ?? DBNull.Value);
    }

    private static LaunchRecord ReadRecord(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        TaskId = Guid.Parse(reader.GetString(1)),
        TaskName = reader.GetString(2),
        Trigger = Enum.Parse<LaunchTrigger>(reader.GetString(3)),
        SessionId = reader.GetInt32(4),
        LogonTime = Parse(reader.GetString(5)),
        ScheduledTime = Parse(reader.GetString(6)),
        StartedTime = reader.IsDBNull(7) ? null : Parse(reader.GetString(7)),
        ReadyTime = reader.IsDBNull(8) ? null : Parse(reader.GetString(8)),
        ProcessId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
        Succeeded = reader.GetInt32(10) == 1,
        ErrorMessage = reader.IsDBNull(11) ? null : reader.GetString(11),
    };

    private static string Format(DateTimeOffset value) => value.ToString("O", CultureInfo.InvariantCulture);

    private static string? FormatOptional(DateTimeOffset? value) => value is { } v ? Format(v) : null;

    private static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
