using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FolderCompass.Services;

namespace FolderCompass.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public SqliteStore Store { get; } = new();
    public ScannerService Scanner { get; } = new();
    public ExtensionService Extensions { get; }
    public ShellService Shell { get; } = new();
    public FolderService Folders { get; } = new();
    public FileService Files { get; } = new();
    public PathListService PathList { get; } = new();
    public CacheService Cache { get; }
    public TrayService Tray { get; } = new();
    public ObsidianService Obsidian { get; }

    [ObservableProperty] private object _currentView;

    public MainViewModel()
    {
        Extensions = new ExtensionService(Store);
        Cache = new CacheService(Store);
        Obsidian = new ObsidianService(Store);
        _currentView = new StartViewModel(this);
    }

    public void NavigateToExplorer(string rootPath) =>
        CurrentView = new ExplorerViewModel(this, rootPath);

    public void NavigateToStart() =>
        CurrentView = new StartViewModel(this);

    [RelayCommand]
    private void OpenSettings() => CurrentView = new SettingsViewModel(this);
}