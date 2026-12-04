using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Models;
using FolderCompass.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FolderCompass.ViewModels;

public partial class ObsidianNoteDialogViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public IReadOnlyList<FileSystemItem> Items { get; }
    public int ItemsCount => Items.Count;

    private List<string> _templatePaths = new();

    [ObservableProperty] private ObservableCollection<string> _templateNames = new();
    [ObservableProperty] private int _selectedTemplateIndex = -1;
    [ObservableProperty] private bool _oneNoteForAll = true;
    [ObservableProperty] private string _destinationFolder = "";
    [ObservableProperty] private string _singleNoteTitle = "";
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private bool _isCreated;
    [ObservableProperty] private ObservableCollection<string> _createdNotes = new();

    public ObsidianNoteDialogViewModel(MainViewModel main, IReadOnlyList<FileSystemItem> items)
    {
        _main = main;
        Items = items;
        _singleNoteTitle = $"Файлы ({items.Count})";

        var dest = main.Obsidian.GetSetting("obsidian_notes_folder");
        var vault = main.Obsidian.GetSetting("obsidian_vault_path");
        _destinationFolder = !string.IsNullOrWhiteSpace(dest) ? dest
            : !string.IsNullOrWhiteSpace(vault) ? vault : "";

        ReloadTemplates();
    }

    public void ReloadTemplates()
    {
        _templatePaths = _main.Obsidian.ListTemplates();
        TemplateNames.Clear();
        foreach (var t in _templatePaths) TemplateNames.Add(Path.GetFileNameWithoutExtension(t));
        if (TemplateNames.Count == 0)
            StatusText = "Шаблоны не найдены: укажите папку шаблонов в Настройках → Obsidian.";
    }

    [RelayCommand]
    private void BrowseDestination()
    {
        var dlg = new OpenFolderDialog { Title = "Куда сохранять заметки" };
        if (dlg.ShowDialog() == true)
        {
            DestinationFolder = dlg.FolderName;
            _main.Obsidian.SetSetting("obsidian_notes_folder", dlg.FolderName);
        }
    }

    [RelayCommand]
    private void Create()
    {
        if (_templatePaths.Count == 0 || SelectedTemplateIndex < 0 || SelectedTemplateIndex >= _templatePaths.Count)
        { StatusText = "Выберите шаблон заметки"; return; }
        if (string.IsNullOrWhiteSpace(DestinationFolder))
        { StatusText = "Укажите папку, куда создать заметку"; return; }

        var (created, err) = _main.Obsidian.CreateNotes(
            Items, _templatePaths[SelectedTemplateIndex], OneNoteForAll, DestinationFolder, SingleNoteTitle);

        if (err != null) { StatusText = $"Ошибка: {err}"; return; }

        CreatedNotes.Clear();
        foreach (var c in created) CreatedNotes.Add(c);
        IsCreated = true;
        StatusText = $"Создано заметок: {created.Count} в {DestinationFolder}";
    }

    [RelayCommand]
    private void OpenInObsidian(string path) =>
        Process.Start(new ProcessStartInfo { FileName = ObsidianService.ObsidianUri(path), UseShellExecute = true });

    [RelayCommand]
    private void ShowInFolder(string path) => _main.Shell.OpenLocation(path);
}