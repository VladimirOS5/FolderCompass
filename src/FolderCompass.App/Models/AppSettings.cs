namespace FolderCompass.Models;

public class AppSettings
{
    public bool ShowHiddenFiles { get; set; } = false;
    public bool ShowSystemFiles { get; set; } = false;
    public bool ShowEmptyFolders { get; set; } = true;
    public bool WarnExecutables { get; set; } = true;
    public bool LaunchWithWindows { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public string Theme { get; set; } = "light";
}