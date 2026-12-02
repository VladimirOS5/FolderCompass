using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Models;
using FolderCompass.Views;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace FolderCompass.ViewModels;

public partial class ExplorerViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private CancellationTokenSource? _cts;

    public string RootPath { get; }

    [ObservableProperty] private ObservableCollection<FileSystemItem> _rootItems = new();
    [ObservableProperty] private FileSystemItem? _selectedItem;
    [ObservableProperty] private string _statusText = "Готов";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private ExtensionInfo? _currentExtensionInfo;

    public ExplorerViewModel(MainViewModel main, string rootPath)
    {
        _main = main;
        RootPath = rootPath;
        _ = LoadRootAsync();
    }

    private async Task LoadRootAsync()
    {
        if (!Directory.Exists(RootPath)) { StatusText = "Папка не найдена"; return; }
        _cts?.Cancel(); _cts = new CancellationTokenSource();
        IsBusy = true; StatusText = $"Сканирование: {RootPath}";
        var progress = new Progress<string>(m => StatusText = m);
        try
        {
            RootItems.Clear();
            var items = await _main.Scanner.ScanRootAsync(RootPath, progress, _cts.Token);
            foreach (var i in items) RootItems.Add(i);
            StatusText = $"Готово. Элементов: {items.Count}";
        }
        catch (OperationCanceledException) { StatusText = "Отменено"; }
        catch (Exception ex) { StatusText = $"Ошибка: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    partial void OnSelectedItemChanged(FileSystemItem? value)
    {
        CurrentExtensionInfo = value?.Extension == null ? null : _main.Extensions.GetInfo(value.Extension);
    }

    public async Task ExpandNodeAsync(FileSystemItem node)
    {
        if (node.IsLoaded || !node.IsDirectory) return;
        try
        {
            var children = await _main.Scanner.ScanFolderAsync(node.FullPath);
            foreach (var c in children) node.Children.Add(c);
            node.IsLoaded = true;
        }
        catch (Exception ex) { StatusText = $"Ошибка: {ex.Message}"; }
    }

    [RelayCommand] private void GoHome() => _main.NavigateToStart();

    [RelayCommand] private void Refresh() => _ = LoadRootAsync();

    [RelayCommand] private void CancelScan() { _cts?.Cancel(); }

    [RelayCommand]
    private void OpenFile()
    {
        if (SelectedItem == null || !File.Exists(SelectedItem.FullPath)) return;
        if (_main.Shell.IsDangerous(SelectedItem.FullPath) || _main.Shell.HasMaskedExtension(SelectedItem.FullPath))
        {
            var warn = new WarningDialog { DataContext = new WarningDialogViewModel(SelectedItem.FullPath) };
            if (warn.ShowDialog() != true) return;
        }
        try { _main.Shell.OpenFile(SelectedItem.FullPath); }
        catch (Exception ex) { MessageBox.Show($"Не удалось открыть: {ex.Message}"); }
    }

    [RelayCommand]
    private void OpenLocation()
    {
        if (SelectedItem == null) return;
        _main.Shell.OpenLocation(SelectedItem.FullPath);
    }

    [RelayCommand]
    private void CopyPath()
    {
        if (SelectedItem == null) return;
        _main.Shell.CopyPath(SelectedItem.FullPath);
        StatusText = "Путь скопирован";
    }

    [RelayCommand]
    private void ShowExtensionInfo()
    {
        if (SelectedItem == null) return;
        var ext = SelectedItem.Extension ?? Path.GetExtension(SelectedItem.FullPath);
        var info = _main.Extensions.GetInfo(ext);
        var dlg = new ExtensionInfoDialog { DataContext = new ExtensionInfoDialogViewModel(info, ext ?? "—") };
        dlg.ShowDialog();
    }

    [RelayCommand]
    private void CreateFolder()
    {
        if (SelectedItem == null && RootItems.Count == 0) return;
        var target = SelectedItem?.IsDirectory == true ? SelectedItem.FullPath : RootPath;
        var dlg = new CreateFolderDialog { DataContext = new CreateFolderDialogViewModel(target) };
        if (dlg.ShowDialog() != true) return;
        var (ok, err) = _main.Folders.Create(target, dlg.FolderName);
        if (!ok) { MessageBox.Show(err); return; }
        StatusText = $"Папка создана: {dlg.FolderName}";
        _ = LoadRootAsync();
    }

        [RelayCommand]
    private void CreateFile()
    {
        var target = SelectedItem?.IsDirectory == true ? SelectedItem.FullPath : RootPath;
        var dlg = new CreateFileDialog { DataContext = new CreateFileDialogViewModel(target) };
        if (dlg.ShowDialog() != true) return;
        var (ok, err, path) = _main.Files.Create(target, dlg.FileName);
        if (!ok) { MessageBox.Show(err); return; }
        StatusText = $"Файл создан: {Path.GetFileName(path ?? "")}";
        _ = LoadRootAsync();
    }

    [RelayCommand]
    private void ShowAllPaths()
    {
        var vm = new PathsViewModel(_main, RootPath);
        var win = new PathsWindow { DataContext = vm, Owner = Application.Current.MainWindow };
        win.Show();
    }
}