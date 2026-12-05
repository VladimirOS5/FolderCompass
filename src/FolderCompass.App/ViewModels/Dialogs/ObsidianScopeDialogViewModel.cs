using CommunityToolkit.Mvvm.ComponentModel;

namespace FolderCompass.ViewModels;

/// <summary>Выбор области: папки как объекты или папки со всем содержимым.</summary>
public partial class ObsidianScopeDialogViewModel : ObservableObject
{
    public int FolderCount { get; }
    public int FileCount { get; }

    [ObservableProperty] private bool _includeContents = true;

    public ObsidianScopeDialogViewModel(int folderCount, int fileCount)
    {
        FolderCount = folderCount;
        FileCount = fileCount;
    }
}