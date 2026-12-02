using FolderCompass.Models;
using Microsoft.Data.Sqlite;

namespace FolderCompass.Services;

public class ExtensionService
{
    private readonly SqliteStore _store;
    public ExtensionService(SqliteStore store) => _store = store;

    public ExtensionInfo? GetInfo(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension)) return null;
        var ext = extension.TrimStart('.').ToLowerInvariant();

        using var conn = _store.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ext,name,category,short_desc,long_desc,programs,risk,source FROM ext_descriptions WHERE ext = @ext";
        cmd.Parameters.AddWithValue("@ext", ext);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new ExtensionInfo
        {
            Extension = reader.GetString(0),
            Name = reader.GetString(1),
            Category = reader.GetString(2),
            ShortDescription = reader.IsDBNull(3) ? "" : reader.GetString(3),
            LongDescription = reader.IsDBNull(4) ? "" : reader.GetString(4),
            Programs = reader.IsDBNull(5) ? "" : reader.GetString(5),
            Risk = reader.GetString(6),
            Source = reader.GetString(7)
        };
    }

    public void UpsertUserDescription(ExtensionInfo info)
    {
        using var conn = _store.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO ext_descriptions (ext,name,category,short_desc,long_desc,programs,risk,source)
                            VALUES (@ext,@name,@cat,@short,@long,@prog,@risk,@src)
                            ON CONFLICT(ext) DO UPDATE SET
                              name=excluded.name, category=excluded.category,
                              short_desc=excluded.short_desc, long_desc=excluded.long_desc,
                              programs=excluded.programs, risk=excluded.risk, source=excluded.source";
        cmd.Parameters.AddWithValue("@ext", info.Extension.TrimStart('.').ToLowerInvariant());
        cmd.Parameters.AddWithValue("@name", info.Name);
        cmd.Parameters.AddWithValue("@cat", info.Category);
        cmd.Parameters.AddWithValue("@short", (object?)info.ShortDescription ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@long", (object?)info.LongDescription ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@prog", (object?)info.Programs ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@risk", info.Risk);
        cmd.Parameters.AddWithValue("@src", "user");
        cmd.ExecuteNonQuery();
    }
}