using System.Windows;

namespace FolderCompass.Views;

public partial class CreateFolderDialog : Window
{
    public CreateFolderDialog() => InitializeComponent();
    public string FolderName => ((ViewModels.CreateFolderDialogViewModel)DataContext).FolderName;
}