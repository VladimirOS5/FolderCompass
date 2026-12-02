using Microsoft.Data.Sqlite;
using System.IO;

namespace FolderCompass.Services;

public class SqliteStore
{
    private readonly string _dbPath;
    public string DbPath => _dbPath;

    public SqliteStore()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FolderCompass");
        Directory.CreateDirectory(folder);
        _dbPath = Path.Combine(folder, "foldercompass.db");
    }

    public SqliteConnection Open()
    {
        var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;";
        pragma.ExecuteNonQuery();
        InitializeSchema(conn);
        return conn;
    }

    private void InitializeSchema(SqliteConnection conn)
    {
        var schemaFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "schema.sql");
        if (!File.Exists(schemaFile)) return;

        var sql = File.ReadAllText(schemaFile);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();

        // Применяем миграции по очереди
        var migrationsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "migrations");
        if (!Directory.Exists(migrationsDir)) return;

        foreach (var file in Directory.EnumerateFiles(migrationsDir, "*.sql").OrderBy(f => f))
        {
            using var mig = conn.CreateCommand();
            mig.CommandText = File.ReadAllText(file);
            mig.ExecuteNonQuery();
        }
    }
}