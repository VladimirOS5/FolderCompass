using System.IO;
using System.Text;

namespace FolderCompass.Services;

public class PathListService
{
    public List<string> CollectAllPaths(string rootPath, bool includeSubfolders = true)
    {
        var result = new List<string>();
        if (!Directory.Exists(rootPath)) return result;

        try
        {
            foreach (var f in Directory.EnumerateFiles(rootPath))
                result.Add(f);

            if (includeSubfolders)
            {
                foreach (var d in Directory.EnumerateDirectories(rootPath))
                    result.AddRange(CollectAllPaths(d, true));
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        return result;
    }

    public void ExportTxt(string outputPath, IEnumerable<string> paths)
    {
        File.WriteAllLines(outputPath, paths, Encoding.UTF8);
    }

    public void ExportCsv(string outputPath, IEnumerable<string> paths)
    {
        using var writer = new StreamWriter(outputPath, false, Encoding.UTF8);
        writer.WriteLine("\"path\"");
        foreach (var p in paths)
            writer.WriteLine($"\"{p.Replace("\"", "\"\"")}\"");
    }
}