using FolderCompass.Services;
using System.IO;
using Xunit;

namespace FolderCompass.Tests;

public class ScannerServiceTests
{
    [Fact]
    public async Task ScanRoot_ReturnsEmptyForMissingFolder()
    {
        var s = new ScannerService();
        var items = await s.ScanRootAsync(@"C:\this\folder\does\not\exist");
        Assert.Empty(items);
    }

    [Fact]
    public async Task ScanRoot_ReturnsRealContent()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            File.WriteAllText(Path.Combine(tmp, "a.txt"), "x");
            Directory.CreateDirectory(Path.Combine(tmp, "sub"));

            var s = new ScannerService();
            var items = await s.ScanRootAsync(tmp);
            Assert.Equal(2, items.Count);
        }
        finally { Directory.Delete(tmp, true); }
    }
}