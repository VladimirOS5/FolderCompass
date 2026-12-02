using System.IO;

namespace FolderCompass.Services;

public class FolderService
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
        { "CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9",
          "LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9" };

    public (bool ok, string? error) Create(string parentPath, string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName)) return (false, "Имя папки не может быть пустым");
        if (Reserved.Contains(folderName)) return (false, $"Имя {folderName} зарезервировано Windows");
        if (folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return (false, "Имя содержит недопустимые символы");

        var full = Path.Combine(parentPath, folderName);
        if (Directory.Exists(full)) return (false, "Папка уже существует");
        if (File.Exists(full)) return (false, "Существует файл с таким именем");

        try { Directory.CreateDirectory(full); return (true, null); }
        catch (Exception ex) { return (false, ex.Message); }
    }
}