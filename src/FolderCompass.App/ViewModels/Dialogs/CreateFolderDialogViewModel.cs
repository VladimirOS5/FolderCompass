using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Windows;

namespace FolderCompass.ViewModels;

public partial class CreateFolderDialogViewModel : ObservableObject
{
    public string ParentPath { get; }
    [ObservableProperty] private string _folderName = "";

    public CreateFolderDialogViewModel(string parentPath) => ParentPath = parentPath;

    [RelayCommand]
    private void Create(Window window) { window.DialogResult = true; window.Close(); }

    [RelayCommand]
    private void Cancel(Window window) => window.Close();
}

public partial class CreateFileDialogViewModel : ObservableObject
{
    public string ParentPath { get; }
    [ObservableProperty] private string _fileName = "";
    [ObservableProperty] private string _selectedType = ".txt";
    public string[] AvailableTypes { get; } = { ".txt", ".md", ".docx", ".xlsx" };

    public CreateFileDialogViewModel(string parentPath) => ParentPath = parentPath;

    partial void OnSelectedTypeChanged(string value)
    {
        var baseName = string.IsNullOrWhiteSpace(FileName) ? "Новый файл"
            : Path.GetFileNameWithoutExtension(FileName);
        FileName = baseName + value;
    }

    [RelayCommand]
    private void Create(Window window)
    {
        if (string.IsNullOrWhiteSpace(FileName)) return;
        if (!Path.HasExtension(FileName)) FileName += SelectedType;
        window.DialogResult = true;
        window.Close();
    }

    [RelayCommand]
    private void Cancel(Window window) => window.Close();
}

public partial class WarningDialogViewModel : ObservableObject
{
    public string FilePath { get; }
    public WarningDialogViewModel(string filePath) => FilePath = filePath;

    [RelayCommand] private void Accept(Window w) { w.DialogResult = true; w.Close(); }
    [RelayCommand] private void Reject(Window w) { w.DialogResult = false; w.Close(); }
}

public partial class ExtensionInfoDialogViewModel : ObservableObject
{
    public FolderCompass.Models.ExtensionInfo? Info { get; }
    public string Extension { get; }
    public bool IsUnknown => Info == null;

    public ExtensionInfoDialogViewModel(FolderCompass.Models.ExtensionInfo? info, string extension)
    {
        Info = info;
        Extension = extension;
    }

    [RelayCommand] private void Close(Window w) => w.Close();
}