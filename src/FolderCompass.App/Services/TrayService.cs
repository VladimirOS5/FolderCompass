using System.Reflection;
using System.Windows;

namespace FolderCompass.Services;

/// <summary>
/// Сервис фонового режима: сворачивание в трей и автозагрузка.
/// Использует Hardcodet.NotifyIcon.Wpf. Реальная интеграция — в App.xaml.cs.
/// </summary>
public class TrayService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "FolderCompass";

    public bool IsAutoStartEnabled()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        return key?.GetValue(AppName) != null;
    }

    public void SetAutoStart(bool enabled)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath, true);
        if (key == null) return;
        if (enabled)
        {
            var exe = Assembly.GetExecutingAssembly().Location;
            key.SetValue(AppName, $"\"{exe}\"");
        }
        else
        {
            key.DeleteValue(AppName, false);
        }
    }
}