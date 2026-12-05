using FolderCompass.Models;
using System.IO;

namespace FolderCompass.Services;

/// <summary>
/// Фоновое дерево папок Obsidian-vault с кэшем на 10 минут.
/// Сканируются только папки; скрытые (начинающиеся с '.') пропускаются.
/// </summary>
public static class VaultService
{
    private static readonly object Sync = new();
    private static List<FileSystemItem>? _cache;
    private static string _cacheRoot = "";
    private static DateTime _cacheTime;

    public static Task<List<FileSystemItem>> GetFolderTreeAsync(string vaultRoot, bool force = false)
    {
        return Task.Run(() =>
        {
            lock (Sync)
            {
                if (!force && _cache is not null && _cacheRoot == vaultRoot
                    && DateTime.Now - _cacheTime < TimeSpan.FromMinutes(10))
                {
                    return _cache;
                }

                var tree = ScanFolders(vaultRoot);
                _cache = tree;
                _cacheRoot = vaultRoot;
                _cacheTime = DateTime.Now;
                return tree;
            }
        });
    }

    private static List<FileSystemItem> ScanFolders(string root)
    {
        var result = new List<FileSystemItem>();
        if (!Directory.Exists(root)) return result;

        foreach (var dir in SafeEnumerateDirectories(root))
        {
            var node = new FileSystemItem(dir, true);
            FillChildren(node);
            result.Add(node);
        }
        return result;
    }

    private static void FillChildren(FileSystemItem node)
    {
        foreach (var dir in SafeEnumerateDirectories(node.FullPath))
        {
            var child = new FileSystemItem(dir, true);
            node.Children.Add(child);
            FillChildren(child);
        }
    }

    private static IEnumerable<string> SafeEnumerateDirectories(string path)
    {
        IEnumerable<string> dirs;
        try { dirs = Directory.EnumerateDirectories(path); }
        catch (UnauthorizedAccessException) { yield break; }
        catch (IOException) { yield break; }

        foreach (var dir in dirs)
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith(".")) continue; // .obsidian и прочие скрытые
            yield return dir;
        }
    }
}