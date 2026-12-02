using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace FolderCompass.ViewModels;

public partial class PathsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public string RootPath { get; }

    [ObservableProperty] private ObservableCollection<string> _paths = new();
    [ObservableProperty] private bool _includeSubfolders = true;
    [ObservableProperty] private string _filter = "";
    [ObservableProperty] private string _statusText = "";

    public PathsViewModel(MainViewModel main, string rootPath)
    {
        _main = main;
        RootPath = rootPath;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        StatusText = "Сбор путей...";
        var list = await Task.Run(() => _main.PathList.CollectAllPaths(RootPath, IncludeSubfolders));

        Paths.Clear();
        foreach (var p in list)
        {
            if (!string.IsNullOrWhiteSpace(Filter) &&
                !Path.GetExtension(p).Contains(Filter, StringComparison.OrdinalIgnoreCase) &&
                !Path.GetFileName(p).Contains(Filter, StringComparison.OrdinalIgnoreCase))
                continue;
            Paths.Add(p);
        }
        StatusText = $"Всего путей: {Paths.Count}";
    }

    partial void OnIncludeSubfoldersChanged(bool value) => _ = LoadAsync();
    partial void OnFilterChanged(string value) => _ = LoadAsync();

    [RelayCommand]
    private void CopyAll()
    {
        var text = string.Join(Environment.NewLine, Paths);
        Clipboard.SetText(text);
        StatusText = "Скопировано в буфер";
    }

    [RelayCommand]
    private void ExportTxt()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt",
            FileName = "paths.txt"
        };
        if (dlg.ShowDialog() == true)
        {
            _main.PathList.ExportTxt(dlg.FileName, Paths);
            StatusText = $"Экспортировано в {dlg.FileName}";
        }
    }

    [RelayCommand]
    private void ExportCsv()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = "paths.csv"
        };
        if (dlg.ShowDialog() == true)
        {
            _main.PathList.ExportCsv(dlg.FileName, Paths);
            StatusText = $"Экспортировано в {dlg.FileName}";
        }
    }
}