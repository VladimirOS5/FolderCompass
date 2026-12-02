using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;

namespace FolderCompass.ViewModels;

public partial class StartViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    [ObservableProperty] private ObservableCollection<string> _recentFolders = new();

    public StartViewModel(MainViewModel main)
    {
        _main = main;
        LoadRecent();
    }

    private void LoadRecent()
    {
        try
        {
            using var conn = _main.Store.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT path FROM recent_folders ORDER BY last_opened DESC LIMIT 10";
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) RecentFolders.Add(reader.GetString(0));
        }
        catch { }
    }

    [RelayCommand]
    private void ChooseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Выберите папку" };
        if (dialog.ShowDialog() == true)
            OpenFolder(dialog.FolderName);
    }

    [RelayCommand]
    private void OpenFolder(string? path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
        SaveRecent(path);
        _main.NavigateToExplorer(path);
    }

    private void SaveRecent(string path)
    {
        try
        {
            using var conn = _main.Store.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO recent_folders (path, last_opened) VALUES (@p, @d)
                                ON CONFLICT(path) DO UPDATE SET last_opened = @d";
            cmd.Parameters.AddWithValue("@p", path);
            cmd.Parameters.AddWithValue("@d", DateTime.UtcNow.ToString("o"));
            cmd.ExecuteNonQuery();
        }
        catch { }
    }
}