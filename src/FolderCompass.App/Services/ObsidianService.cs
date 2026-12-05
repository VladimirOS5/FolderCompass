using FolderCompass.Models;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Text;

namespace FolderCompass.Services;

public class ObsidianService
{
    private readonly SqliteStore _store;
    public ObsidianService(SqliteStore store) => _store = store;

    public string GetSetting(string key)
    {
        using var conn = _store.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM settings WHERE key=@k";
        cmd.Parameters.AddWithValue("@k", key);
        return cmd.ExecuteScalar() as string ?? "";
    }

    public void SetSetting(string key, string value)
    {
        using var conn = _store.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO settings (key,value) VALUES (@k,@v)
                            ON CONFLICT(key) DO UPDATE SET value=@v";
        cmd.Parameters.AddWithValue("@k", key);
        cmd.Parameters.AddWithValue("@v", value);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Шаблоны: из указанной папки, а если она пуста — автопоиск по vault:
    /// файлы "Шаблон*.md" либо любые .md внутри папок *шаблон* / *template*.
    /// </summary>
    public List<string> ListTemplates()
    {
        var folder = GetSetting("obsidian_templates_folder");
        if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
            return Directory.EnumerateFiles(folder, "*.md").OrderBy(f => f).ToList();

        var vault = GetSetting("obsidian_vault_path");
        if (string.IsNullOrWhiteSpace(vault) || !Directory.Exists(vault))
            return new List<string>();

        var found = new List<string>();
        try
        {
            foreach (var file in Directory.EnumerateFiles(vault, "*.md", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var dirName = Path.GetFileName(Path.GetDirectoryName(file) ?? "");

                if (name.StartsWith("Шаблон", StringComparison.OrdinalIgnoreCase)
                    || dirName.Contains("шаблон", StringComparison.OrdinalIgnoreCase)
                    || dirName.Contains("template", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(file);
                }
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        return found.OrderBy(f => f).ToList();
    }

    public string FillTemplate(string templateText, string title, IReadOnlyList<string> paths)
    {
        var lines = templateText.Replace("\r\n", "\n").Split('\n').ToList();
        var today = DateTime.Now.ToString("yyyy-MM-dd");

        for (int i = 0; i < lines.Count; i++)
        {
            var t = lines[i].TrimStart();
            if (t.StartsWith("# Без названия"))
                lines[i] = $"# {title}";
            else if (t.StartsWith("- **Дата:**"))
                lines[i] = $"- **Дата:** {today}";
            else if (t.StartsWith("- **Путь к файлу (внешний):**"))
                lines[i] = $"- **Путь к файлу (внешний):** `{paths[0]}`";
        }

        var sb = new StringBuilder();
        sb.Append(string.Join('\n', lines));
        sb.Append("\n\n## 📎 Файлы\n");
        foreach (var p in paths)
            sb.Append($"- `{p}`\n");
        return sb.ToString();
    }

    public (List<string> created, string? error) CreateNotes(
        IReadOnlyList<FileSystemItem> items,
        string templatePath,
        bool oneNoteForAll,
        string destinationFolder,
        string singleNoteTitle)
    {
        try
        {
            Directory.CreateDirectory(destinationFolder);
            var template = File.Exists(templatePath) ? File.ReadAllText(templatePath, Encoding.UTF8) : "";
            var created = new List<string>();

            if (oneNoteForAll)
            {
                var paths = items.Select(i => i.FullPath).ToList();
                var text = FillTemplate(template, singleNoteTitle, paths);
                var file = UniquePath(destinationFolder, Sanitize(singleNoteTitle) + ".md");
                File.WriteAllText(file, text, Encoding.UTF8);
                created.Add(file);
            }
            else
            {
                foreach (var item in items)
                {
                    var baseName = Path.GetFileNameWithoutExtension(item.FullPath);
                    var text = FillTemplate(template, baseName, new[] { item.FullPath });
                    var file = UniquePath(destinationFolder, Sanitize(baseName) + ".md");
                    File.WriteAllText(file, text, Encoding.UTF8);
                    created.Add(file);
                }
            }
            return (created, null);
        }
        catch (Exception ex) { return (new List<string>(), ex.Message); }
    }

    public static string ObsidianUri(string notePath) =>
        "obsidian://open?path=" + Uri.EscapeDataString(notePath);

    private static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder();
        foreach (var c in name) sb.Append(invalid.Contains(c) ? '_' : c);
        var s = sb.ToString().Trim();
        return string.IsNullOrWhiteSpace(s) ? "Заметка" : s;
    }

    private static string UniquePath(string folder, string fileName)
    {
        var full = Path.Combine(folder, fileName);
        if (!File.Exists(full)) return full;
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        int n = 2;
        while (File.Exists(Path.Combine(folder, $"{baseName} ({n}){ext}"))) n++;
        return Path.Combine(folder, $"{baseName} ({n}){ext}");
    }
}