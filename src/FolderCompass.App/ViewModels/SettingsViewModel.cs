using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Models;
using Microsoft.Data.Sqlite;

namespace FolderCompass.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    [ObservableProperty] private bool _showHiddenFiles;
    [ObservableProperty] private bool _showSystemFiles;
    [ObservableProperty] private bool _showEmptyFolders;
    [ObservableProperty] private bool _warnExecutables;
    [ObservableProperty] private bool _launchWithWindows;
    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private string _statusText = "";

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        Load();
    }

    private void Load()
    {
        try
        {
            using var conn = _main.Store.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT key, value FROM settings";
            using var r = cmd.ExecuteReader();
            var dict = new Dictionary<string, string>();
            while (r.Read()) dict[r.GetString(0)] = r.GetString(1);

            ShowHiddenFiles   = dict.GetValueOrDefault("show_hidden_files") == "true";
            ShowSystemFiles   = dict.GetValueOrDefault("show_system_files") == "true";
            ShowEmptyFolders = dict.GetValueOrDefault("show_empty_folders") == "true";
            WarnExecutables   = dict.GetValueOrDefault("warn_executables") == "true";
            LaunchWithWindows = dict.GetValueOrDefault("launch_with_windows") == "true";
            MinimizeToTray    = dict.GetValueOrDefault("minimize_to_tray") == "true";
        }
        catch { }
    }

    private void SaveAll()
    {
        try
        {
            using var conn = _main.Store.Open();
            using var tx = conn.BeginTransaction();
            var pairs = new (string k, string v)[]
            {
                ("show_hidden_files",   ShowHiddenFiles.ToString().ToLower()),
                ("show_system_files",   ShowSystemFiles.ToString().ToLower()),
                ("show_empty_folders",  ShowEmptyFolders.ToString().ToLower()),
                ("warn_executables",    WarnExecutables.ToString().ToLower()),
                ("launch_with_windows", LaunchWithWindows.ToString().ToLower()),
                ("minimize_to_tray",    MinimizeToTray.ToString().ToLower())
            };
            foreach (var (k, v) in pairs)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO settings (key, value) VALUES (@k,@v) ON CONFLICT(key) DO UPDATE SET value=@v";
                cmd.Parameters.AddWithValue("@k", k);
                cmd.Parameters.AddWithValue("@v", v);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();

            _main.Tray.SetAutoStart(LaunchWithWindows);
            StatusText = "Настройки сохранены";
        }
        catch (Exception ex) { StatusText = $"Ошибка: {ex.Message}"; }
    }

    partial void OnShowHiddenFilesChanged(bool value) => SaveAll();
    partial void OnShowSystemFilesChanged(bool value) => SaveAll();
    partial void OnShowEmptyFoldersChanged(bool value) => SaveAll();
    partial void OnWarnExecutablesChanged(bool value) => SaveAll();
    partial void OnLaunchWithWindowsChanged(bool value) => SaveAll();
    partial void OnMinimizeToTrayChanged(bool value) => SaveAll();

    [RelayCommand] private void Back() => _main.NavigateToStart();
}