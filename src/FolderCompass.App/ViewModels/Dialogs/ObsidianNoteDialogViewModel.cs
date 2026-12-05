using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Models;
using FolderCompass.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;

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
    [ObservableProperty] private ObservableCollection<FileSystemItem> _vaultFolders = new();
    [ObservableProperty] private bool _isLoadingVault;
    [ObservableProperty] private string _vaultRoot = "";
    [ObservableProperty] private string _templatesFolder = "";

    public string VaultDisplay => string.IsNullOrWhiteSpace(VaultRoot)
        ? "не указан — нажмите 📁"
        : VaultRoot;

    public string TemplatesDisplay => string.IsNullOrWhiteSpace(TemplatesFolder)
        ? "автопоиск по vault"
        : TemplatesFolder;

    public ObsidianNoteDialogViewModel(MainViewModel main, IReadOnlyList<FileSystemItem> items)
    {
        _main = main;
        Items = items;
        _singleNoteTitle = $"Файлы ({items.Count})";

        _vaultRoot = main.Obsidian.GetSetting("obsidian_vault_path");
        _templatesFolder = main.Obsidian.GetSetting("obsidian_templates_folder");
        _destinationFolder = main.Obsidian.GetSetting("obsidian_notes_folder");

        ReloadTemplates();
        _ = LoadVaultAsync();
    }

    partial void OnVaultRootChanged(string value) => OnPropertyChanged(nameof(VaultDisplay));
    partial void OnTemplatesFolderChanged(string value) => OnPropertyChanged(nameof(TemplatesDisplay));

    /// <summary>Шаг 1 интеграции: указать папку vault (та, что содержит .obsidian).</summary>
    [RelayCommand]
    private void ConfigureVault()
    {
        var dlg = new OpenFolderDialog { Title = "Папка хранилища Obsidian (содержит .obsidian)" };
        if (dlg.ShowDialog() != true) return;

        _main.Obsidian.SetSetting("obsidian_vault_path", dlg.FolderName);
        VaultRoot = dlg.FolderName;
        ReloadTemplates();
        _ = LoadVaultAsync(force: true);
    }

    /// <summary>Необязательно: явная папка шаблонов (иначе автопоиск).</summary>
    [RelayCommand]
    private void ConfigureTemplates()
    {
        var dlg = new OpenFolderDialog { Title = "Папка шаблонов Obsidian" };
        if (dlg.ShowDialog() != true) return;

        _main.Obsidian.SetSetting("obsidian_templates_folder", dlg.FolderName);
        TemplatesFolder = dlg.FolderName;
        ReloadTemplates();
    }

    public void ReloadTemplates()
    {
        _templatePaths = _main.Obsidian.ListTemplates();
        TemplateNames.Clear();
        foreach (var t in _templatePaths) TemplateNames.Add(Path.GetFileNameWithoutExtension(t));
        StatusText = TemplateNames.Count == 0
            ? "Шаблоны не найдены: укажите Vault (📁) и при необходимости папку шаблонов (📁)"
            : $"Шаблонов найдено: {TemplateNames.Count}";
    }

    private async Task LoadVaultAsync(bool force = false)
    {
        if (string.IsNullOrWhiteSpace(VaultRoot))
        {
            StatusText = "Шаг 1: нажмите 📁 напротив «Vault» и выберите C:\\Users\\77tvl\\Documents\\Знания";
            return;
        }

        IsLoadingVault = true;
        try
        {
            var tree = await VaultService.GetFolderTreeAsync(VaultRoot, force);
            VaultFolders.Clear();
            foreach (var node in tree) VaultFolders.Add(node);

            FixDestinationIfWrong();
            SuggestDestination();
        }
        finally
        {
            IsLoadingVault = false;
        }
    }

    /// <summary>Если путь сохранения указывает внутрь папки шаблонов — сбрасываем и предлагаем Inbox.</summary>
    private void FixDestinationIfWrong()
    {
        if (string.IsNullOrWhiteSpace(TemplatesFolder)) return;

        var insideTemplates =
            DestinationFolder.Equals(TemplatesFolder, StringComparison.OrdinalIgnoreCase) ||
            DestinationFolder.StartsWith(TemplatesFolder + "\\", StringComparison.OrdinalIgnoreCase);

        if (insideTemplates) DestinationFolder = "";
    }

    private void SuggestDestination()
    {
        if (!string.IsNullOrWhiteSpace(DestinationFolder)) return;
        var target = FindInbox(VaultFolders) ?? VaultFolders.FirstOrDefault();
        if (target is not null) DestinationFolder = target.FullPath;
    }

    private static FileSystemItem? FindInbox(IEnumerable<FileSystemItem> nodes)
    {
        foreach (var n in nodes)
        {
            if (n.Name.Contains("Inbox", StringComparison.OrdinalIgnoreCase)) return n;
            var sub = FindInbox(n.Children);
            if (sub is not null) return sub;
        }
        return null;
    }

    public void SetDestination(FileSystemItem? folder)
    {
        if (folder is null || !folder.IsDirectory) return;
        DestinationFolder = folder.FullPath;
    }

    [RelayCommand] private void RefreshVault() => _ = LoadVaultAsync(force: true);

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
        if (string.IsNullOrWhiteSpace(VaultRoot))
        { StatusText = "Сначала укажите Vault (📁 слева)"; return; }
        if (_templatePaths.Count == 0 || SelectedTemplateIndex < 0 || SelectedTemplateIndex >= _templatePaths.Count)
        { StatusText = "Выберите шаблон заметки"; return; }
        if (string.IsNullOrWhiteSpace(DestinationFolder))
        { StatusText = "Выберите папку vault слева или укажите путь"; return; }

        var (created, err) = _main.Obsidian.CreateNotes(
            Items, _templatePaths[SelectedTemplateIndex], OneNoteForAll, DestinationFolder, SingleNoteTitle);

        if (err != null) { StatusText = $"Ошибка: {err}"; return; }

        CreatedNotes.Clear();
        foreach (var c in created) CreatedNotes.Add(c);
        IsCreated = true;
        _main.Obsidian.SetSetting("obsidian_notes_folder", DestinationFolder);
        StatusText = $"Создано заметок: {created.Count} в {DestinationFolder}";
    }

    [RelayCommand]
    private void OpenInObsidian(string path) =>
        Process.Start(new ProcessStartInfo { FileName = ObsidianService.ObsidianUri(path), UseShellExecute = true });

    [RelayCommand]
    private void ShowInFolder(string path) => _main.Shell.OpenLocation(path);
}