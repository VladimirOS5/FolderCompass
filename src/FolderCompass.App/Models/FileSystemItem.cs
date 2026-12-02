using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FolderCompass.Models;

public partial class FileSystemItem : ObservableObject
{
    public string Name { get; }
    public string FullPath { get; }
    public bool IsDirectory { get; }
    public string? Extension { get; }
    public long? Size { get; }
    public DateTime? LastModified { get; }

    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isLoaded;
    [ObservableProperty] private bool _isDummy;

    public ObservableCollection<FileSystemItem> Children { get; } = new();

    public FileSystemItem(string path, bool isDirectory, long? size = null, DateTime? lastModified = null)
    {
        FullPath = path;
        IsDirectory = isDirectory;
        Name = System.IO.Path.GetFileName(path);
        Extension = isDirectory ? null : System.IO.Path.GetExtension(path)?.ToLowerInvariant();
        Size = size;
        LastModified = lastModified;
    }

    public static FileSystemItem Dummy => new("(загрузка...)", false) { IsDummy = true };
}