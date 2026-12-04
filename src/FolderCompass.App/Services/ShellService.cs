using Microsoft.VisualBasic.FileIO;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FolderCompass.Services;

public class ShellService
{
    public static readonly string[] DangerousExtensions =
        { ".exe", ".bat", ".cmd", ".ps1", ".msi", ".jar", ".vbs", ".js", ".wsf", ".scr", ".cpl" };

    public bool IsDangerous(string path)
    {
        var ext = Path.GetExtension(path)?.ToLowerInvariant();
        return ext != null && DangerousExtensions.Contains(ext);
    }

    public bool HasMaskedExtension(string path) => Path.GetFileName(path).Count(c => c == '.') >= 2;

    public void OpenFile(string path) =>
        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });

    public void OpenLocation(string path) =>
        Process.Start("explorer.exe", $"/select,\"{path}\"");

    public void CopyPaths(IEnumerable<string> paths) =>
        Clipboard.SetText(string.Join(Environment.NewLine, paths));

    public void CopyNames(IEnumerable<string> paths) =>
        Clipboard.SetText(string.Join(Environment.NewLine, paths.Select(Path.GetFileName)));

    public void CopyFiles(IEnumerable<string> paths)
    {
        var col = new StringCollection();
        foreach (var p in paths) col.Add(p);
        Clipboard.SetFileDropList(col);
    }

    public void CutFiles(IEnumerable<string> paths)
    {
        var data = new DataObject();
        var col = new StringCollection();
        foreach (var p in paths) col.Add(p);
        data.SetFileDropList(col);
        data.SetData("Preferred DropEffect", new MemoryStream(new byte[] { 2, 0, 0, 0 })); // Move
        Clipboard.SetDataObject(data, true);
    }

    public (bool ok, string? error) DeleteToRecycleBin(string path, bool isDirectory)
    {
        try
        {
            if (isDirectory)
                FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            else
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            return (true, null);
        }
        catch (Exception ex) { return (false, ex.Message); }
    }
}