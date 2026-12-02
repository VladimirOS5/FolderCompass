namespace FolderCompass.Models;

public class ExtensionInfo
{
    public string Extension { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string ShortDescription { get; set; } = "";
    public string LongDescription { get; set; } = "";
    public string Programs { get; set; } = "";
    public string Risk { get; set; } = "low";
    public string Source { get; set; } = "built-in";
}