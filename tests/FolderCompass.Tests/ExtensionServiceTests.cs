using FolderCompass.Services;
using Xunit;

namespace FolderCompass.Tests;

public class ExtensionServiceTests
{
    [Fact]
    public void GetInfo_ReturnsBuiltInExtension()
    {
        var store = new SqliteStore();
        var service = new ExtensionService(store);
        var info = service.GetInfo(".pdf");
        Assert.NotNull(info);
        Assert.Equal("pdf", info!.Extension);
        Assert.Equal("Документы", info.Category);
    }

    [Fact]
    public void GetInfo_ReturnsNullForUnknown()
    {
        var store = new SqliteStore();
        var service = new ExtensionService(store);
        Assert.Null(service.GetInfo(".zzzzz_unknown"));
    }
}