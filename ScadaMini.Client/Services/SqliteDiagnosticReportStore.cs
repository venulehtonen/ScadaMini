using System.Text.Json;
using Microsoft.Data.Sqlite;
using ScadaMini.Client.Models;

namespace ScadaMini.Client.Services;

public sealed class SqliteDiagnosticReportStore(string databasePath) : IDiagnosticReportStore
{
    private readonly string _databasePath = Path.GetFullPath(databasePath);

    public Task SaveAsync(FanTestResult report) => Task.Run(() =>
    {
        using var connection = OpenDatabase();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO diagnostic_reports (id, created_at, payload)
            VALUES ($id, $createdAt, $payload)
            ON CONFLICT(id) DO NOTHING;
            """;
        // Older FanApp builds omitted the ID. Use their UTC timestamp as a stable import key.
        var timestamp = report.Timestamp.ToUniversalTime().Ticks;
        var id = report.Id == Guid.Empty ? $"legacy-{timestamp}" : report.Id.ToString("D");
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$createdAt", timestamp);
        command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(report));
        command.ExecuteNonQuery();
    });

    public Task<FanTestResult[]> ReadAllAsync(CancellationToken cancellationToken) => Task.Run(() =>
    {
        using var connection = OpenDatabase();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM diagnostic_reports ORDER BY created_at DESC, id DESC;";
        using var rows = command.ExecuteReader();
        List<FanTestResult> reports = [];
        while (rows.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            reports.Add(JsonSerializer.Deserialize<FanTestResult>(rows.GetString(0))
                ?? throw new InvalidDataException("A saved diagnostic report is empty."));
        }

        return reports.ToArray();
    }, cancellationToken);

    private SqliteConnection OpenDatabase()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            Pooling = false
        }.ToString());

        try
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS diagnostic_reports (
                    id TEXT PRIMARY KEY NOT NULL,
                    created_at INTEGER NOT NULL,
                    payload TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
