using FolderCompass.Models;
using System.IO;

namespace FolderCompass.Services;

public class ScannerService
{
    public Task<List<FileSystemItem>> ScanRootAsync(
        string rootPath,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = new List<FileSystemItem>();
            if (!Directory.Exists(rootPath)) return result;

            progress?.Report($"Сканирование {rootPath}...");

            foreach (var dir in SafeEnumerateDirectories(rootPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try { result.Add(new FileSystemItem(dir, true, lastModified: new DirectoryInfo(dir).LastWriteTime)); }
                catch { }
            }
            foreach (var file in SafeEnumerateFiles(rootPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    result.Add(new FileSystemItem(file, false, fi.Length, fi.LastWriteTime));
                }
                catch { }
            }

            progress?.Report($"Найдено элементов: {result.Count}");
            return result;
        }, cancellationToken);
    }

    public Task<List<FileSystemItem>> ScanFolderAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ScanFolder(folderPath, cancellationToken), cancellationToken);
    }

    /// <summary>Плоский рекурсивный сбор всех вложенных папок и файлов (без ограничений глубины).</summary>
    public List<FileSystemItem> CollectRecursive(string folderPath)
    {
        var result = new List<FileSystemItem>();
        var stack = new Stack<string>();
        stack.Push(folderPath);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            IEnumerable<string> entries;
            try { entries = Directory.EnumerateFileSystemEntries(current); }
            catch (UnauthorizedAccessException) { continue; }
            catch (IOException) { continue; }

            foreach (var entry in entries)
            {
                try
                {
                    if (Directory.Exists(entry))
                    {
                        var di = new DirectoryInfo(entry);
                        result.Add(new FileSystemItem(entry, true, lastModified: di.LastWriteTime));
                        stack.Push(entry);
                    }
                    else
                    {
                        var fi = new FileInfo(entry);
                        result.Add(new FileSystemItem(entry, false, fi.Length, fi.LastWriteTime));
                    }
                }
                catch { }
            }
        }
        return result;
    }

    private List<FileSystemItem> ScanFolder(string folderPath, CancellationToken cancellationToken)
    {
        var result = new List<FileSystemItem>();
        if (!Directory.Exists(folderPath)) return result;

        foreach (var dir in SafeEnumerateDirectories(folderPath))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { result.Add(new FileSystemItem(dir, true, lastModified: new DirectoryInfo(dir).LastWriteTime)); }
            catch { }
        }
        foreach (var file in SafeEnumerateFiles(folderPath))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var fi = new FileInfo(file);
                result.Add(new FileSystemItem(file, false, fi.Length, fi.LastWriteTime));
            }
            catch { }
        }
        return result;
    }

    private static IEnumerable<string> SafeEnumerateDirectories(string path)
    {
        try { return Directory.EnumerateDirectories(path); }
        catch (UnauthorizedAccessException) { return Array.Empty<string>(); }
        catch (IOException) { return Array.Empty<string>(); }
    }

    private static IEnumerable<string> SafeEnumerateFiles(string path)
    {
        try { return Directory.EnumerateFiles(path); }
        catch (UnauthorizedAccessException) { return Array.Empty<string>(); }
        catch (IOException) { return Array.Empty<string>(); }
    }
}