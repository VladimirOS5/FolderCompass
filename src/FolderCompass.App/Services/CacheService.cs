using FolderCompass.Models;
using Microsoft.Data.Sqlite;
using System.IO;

namespace FolderCompass.Services;

public class CacheService
{
    private readonly SqliteStore _store;
    public CacheService(SqliteStore store) => _store = store;

    public int SaveCache(string rootPath, IEnumerable<FileSystemItem> items)
    {
        using var conn = _store.Open();
        using var tx = conn.BeginTransaction();

        using var del = conn.CreateCommand();
        del.Transaction = tx;
        del.CommandText = "DELETE FROM scan_cache WHERE root_path = @r";
        del.Parameters.AddWithValue("@r", rootPath);
        del.ExecuteNonQuery();

        using var ins = conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = @"INSERT INTO scan_cache (root_path, parent_path, path, name, is_dir, ext, size, mtime, scanned_at)
                            VALUES (@r,@p,@path,@n,@d,@e,@s,@m,@now)";
        ins.Parameters.Add(new SqliteParameter("@r", rootPath));
        ins.Parameters.Add(new SqliteParameter("@p", ""));
        ins.Parameters.Add(new SqliteParameter("@path", ""));
        ins.Parameters.Add(new SqliteParameter("@n", ""));
        ins.Parameters.Add(new SqliteParameter("@d", 0));
        ins.Parameters.Add(new SqliteParameter("@e", DBNull.Value));
        ins.Parameters.Add(new SqliteParameter("@s", DBNull.Value));
        ins.Parameters.Add(new SqliteParameter("@m", ""));
        ins.Parameters.Add(new SqliteParameter("@now", DateTime.UtcNow.ToString("o")));

        int count = 0;
        foreach (var item in items)
        {
            ins.Parameters["@p"].Value = (object?)Path.GetDirectoryName(item.FullPath) ?? DBNull.Value;
            ins.Parameters["@path"].Value = item.FullPath;
            ins.Parameters["@n"].Value = item.Name;
            ins.Parameters["@d"].Value = item.IsDirectory ? 1 : 0;
            ins.Parameters["@e"].Value = (object?)item.Extension ?? DBNull.Value;
            ins.Parameters["@s"].Value = (object?)item.Size ?? DBNull.Value;
            ins.Parameters["@m"].Value = item.LastModified?.ToString("o") ?? "";
            ins.ExecuteNonQuery();
            count++;
        }
        tx.Commit();
        return count;
    }
}