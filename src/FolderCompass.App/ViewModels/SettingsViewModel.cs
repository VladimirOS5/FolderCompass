using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Services;
using Microsoft.Win32;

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
    [ObservableProperty] private bool _isDarkTheme;

    [ObservableProperty] private string _obsidianVaultPath = "";
    [ObservableProperty] private string _obsidianTemplatesFolder = "";
    [ObservableProperty] private string _obsidianNotesFolder = "";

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
            ShowEmptyFolders  = dict.GetValueOrDefault("show_empty_folders") == "true";
            WarnExecutables   = dict.GetValueOrDefault("warn_executables") == "true";
            LaunchWithWindows = dict.GetValueOrDefault("launch_with_windows") == "true";
            MinimizeToTray    = dict.GetValueOrDefault("minimize_to_tray") == "true";
            IsDarkTheme       = dict.GetValueOrDefault("theme") == "dark";

            ObsidianVaultPath       = dict.GetValueOrDefault("obsidian_vault_path", "");
            ObsidianTemplatesFolder = dict.GetValueOrDefault("obsidian_templates_folder", "");
            ObsidianNotesFolder     = dict.GetValueOrDefault("obsidian_notes_folder", "");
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
                ("minimize_to_tray",    MinimizeToTray.ToString().ToLower()),
                ("theme",               IsDarkTheme ? "dark" : "light"),
                ("obsidian_vault_path",       ObsidianVaultPath),
                ("obsidian_templates_folder", ObsidianTemplatesFolder),
                ("obsidian_notes_folder",     ObsidianNotesFolder)
            };
            foreach (var (k, v) in pairs)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO settings (key,value) VALUES (@k,@v)
                                    ON CONFLICT(key) DO UPDATE SET value=@v";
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
    partial void OnObsidianVaultPathChanged(string value) => SaveAll();
    partial void OnObsidianTemplatesFolderChanged(string value) => SaveAll();
    partial void OnObsidianNotesFolderChanged(string value) => SaveAll();

    partial void OnIsDarkThemeChanged(bool value)
    {
        ThemeService.Apply(value ? ThemeService.Dark : ThemeService.Light);
        SaveAll();
    }

    [RelayCommand]
    private void BrowseVault()
    {
        var dlg = new OpenFolderDialog { Title = "Хранилище Obsidian (vault)" };
        if (dlg.ShowDialog() == true) ObsidianVaultPath = dlg.FolderName;
    }

    [RelayCommand]
    private void BrowseTemplates()
    {
        var dlg = new OpenFolderDialog { Title = "Папка с шаблонами заметок" };
        if (dlg.ShowDialog() == true) ObsidianTemplatesFolder = dlg.FolderName;
    }

    [RelayCommand]
    private void BrowseNotes()
    {
        var dlg = new OpenFolderDialog { Title = "Куда создавать заметки" };
        if (dlg.ShowDialog() == true) ObsidianNotesFolder = dlg.FolderName;
    }

    [RelayCommand] private void Back() => _main.NavigateToStart();
}