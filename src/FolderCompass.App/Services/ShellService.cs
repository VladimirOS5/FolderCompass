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

    public bool HasMaskedExtension(string path)
    {
        var name = Path.GetFileName(path);
        // Считаем точки, кроме первой — если больше одной, это маскировка (document.pdf.exe)
        var dots = name.Count(c => c == '.');
        return dots >= 2;
    }

    public void OpenFile(string path)
    {
        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
    }

    public void OpenLocation(string path)
    {
        Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    public void CopyPath(string path)
    {
        Clipboard.SetText(path);
    }
}