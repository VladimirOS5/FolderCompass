using FolderCompass.Services;
using System.IO;
using Xunit;

namespace FolderCompass.Tests;

public class PathListServiceTests
{
    [Fact]
    public void CollectAllPaths_IncludesSubfolders()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        Directory.CreateDirectory(Path.Combine(tmp, "sub"));
        File.WriteAllText(Path.Combine(tmp, "a.txt"), "x");
        File.WriteAllText(Path.Combine(tmp, "sub", "b.txt"), "y");

        try
        {
            var s = new PathListService();
            var paths = s.CollectAllPaths(tmp, true);
            Assert.Equal(2, paths.Count);
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact]
    public void ExportCsv_EscapesQuotes()
    {
        var tmp = Path.GetTempFileName();
        try
        {
            var s = new PathListService();
            s.ExportCsv(tmp, new[] { @"C:\path\with ""quotes""\file.txt" });
            var content = File.ReadAllText(tmp);
            Assert.Contains("\"\"quotes\"\"", content);
        }
        finally { File.Delete(tmp); }
    }
}