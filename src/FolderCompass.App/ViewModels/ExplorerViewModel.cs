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

    partial void OnSelectedItemChanged(FileSystemItem? value) =>
        CurrentExtensionInfo = value?.Extension == null ? null : _main.Extensions.GetInfo(value.Extension);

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

    // ===== выделение =====
    public List<FileSystemItem> GetTargetItems()
    {
        var list = new List<FileSystemItem>();
        CollectChecked(RootItems, list);
        if (list.Count == 0 && SelectedItem != null) list.Add(SelectedItem);
        return list;
    }

    private static void CollectChecked(IEnumerable<FileSystemItem> items, List<FileSystemItem> acc)
    {
        foreach (var i in items)
        {
            if (i.IsChecked) acc.Add(i);
            CollectChecked(i.Children, acc);
        }
    }

    public void SelectAll()
    {
        SetChecked(RootItems, true);
        StatusText = "Отмечены все загруженные элементы";
    }

    public void ClearSelection()
    {
        SetChecked(RootItems, false);
        StatusText = "Отметки сняты";
    }

    private static void SetChecked(IEnumerable<FileSystemItem> items, bool value)
    {
        foreach (var i in items)
        {
            i.IsChecked = value;
            SetChecked(i.Children, value);
        }
    }

    // ===== навигация =====
    [RelayCommand] private void GoHome() => _main.NavigateToStart();
    [RelayCommand] private void Refresh() => _ = LoadRootAsync();
    [RelayCommand] private void CancelScan() => _cts?.Cancel();
    [RelayCommand] private void SelectAllCommand() => SelectAll();
    [RelayCommand] private void ClearSelectionCommand() => ClearSelection();

    // ===== операции =====
    public void OpenFile()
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

    public void OpenLocation()
    {
        if (SelectedItem == null) return;
        _main.Shell.OpenLocation(SelectedItem.FullPath);
    }

    public void CopyPath()
    {
        if (SelectedItem == null) return;
        _main.Shell.CopyPaths(new[] { SelectedItem.FullPath });
        StatusText = "Путь скопирован";
    }

    public void ShowExtensionInfo()
    {
        if (SelectedItem == null) return;
        var ext = SelectedItem.Extension ?? Path.GetExtension(SelectedItem.FullPath);
        var info = _main.Extensions.GetInfo(ext);
        var dlg = new ExtensionInfoDialog { DataContext = new ExtensionInfoDialogViewModel(info, ext ?? "—") };
        dlg.ShowDialog();
    }

    // ===== контекстное меню =====
    public void CtxCopyPaths()
    {
        var items = GetTargetItems();
        _main.Shell.CopyPaths(items.Select(i => i.FullPath));
        StatusText = $"Скопировано путей: {items.Count}";
    }

    public void CtxCopyNames()
    {
        var items = GetTargetItems();
        _main.Shell.CopyNames(items.Select(i => i.FullPath));
        StatusText = $"Скопировано названий: {items.Count}";
    }

    public void CtxCopyFiles()
    {
        var items = GetTargetItems().Where(i => !i.IsDirectory).ToList();
        if (items.Count == 0) { StatusText = "Нет файлов для копирования"; return; }
        _main.Shell.CopyFiles(items.Select(i => i.FullPath));
        StatusText = $"Файлов в буфере: {items.Count}";
    }

    public void CtxCutFiles()
    {
        var items = GetTargetItems();
        _main.Shell.CutFiles(items.Select(i => i.FullPath));
        StatusText = $"Вырезано: {items.Count} (вставьте в проводнике)";
    }

    public void CtxDelete()
    {
        var items = GetTargetItems();
        if (items.Count == 0) return;
        var msg = items.Count == 1
            ? $"Отправить в корзину: {items[0].Name}?"
            : $"Отправить в корзину элементов: {items.Count}?";
        if (MessageBox.Show(msg, "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        int ok = 0;
        foreach (var i in items.ToList())
        {
            var (success, err) = _main.Shell.DeleteToRecycleBin(i.FullPath, i.IsDirectory);
            if (success) ok++; else StatusText = $"Не удалено {i.Name}: {err}";
        }
        StatusText = $"В корзину отправлено: {ok}";
        _ = LoadRootAsync();
    }

    /// <summary>Заметка Obsidian: если в выделении есть папки — сначала диалог области.</summary>
    public void MakeObsidianNote()
    {
        var items = GetTargetItems();
        if (items.Count == 0) { StatusText = "Нечего добавлять в заметку"; return; }

        if (items.Any(i => i.IsDirectory))
        {
            var scopeVm = new ObsidianScopeDialogViewModel(
                items.Count(i => i.IsDirectory),
                items.Count(i => !i.IsDirectory));
            var scopeDlg = new ObsidianScopeDialog
            {
                DataContext = scopeVm,
                Owner = Application.Current.MainWindow
            };
            if (scopeDlg.ShowDialog() != true) return;

            if (scopeVm.IncludeContents)
                items = ExpandRecursive(items);
        }

        var vm = new ObsidianNoteDialogViewModel(_main, items);
        var dlg = new ObsidianNoteDialog { DataContext = vm, Owner = Application.Current.MainWindow };
        dlg.ShowDialog();
    }

    private List<FileSystemItem> ExpandRecursive(List<FileSystemItem> items)
    {
        var result = new List<FileSystemItem>();
        foreach (var i in items)
        {
            result.Add(i);
            if (i.IsDirectory)
                result.AddRange(_main.Scanner.CollectRecursive(i.FullPath));
        }
        return result;
    }

    // ===== создание =====
    [RelayCommand]
    private void CreateFolder()
    {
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