using System.Windows;

namespace FolderCompass.Views;

public partial class CreateFileDialog : Window
{
    public CreateFileDialog() => InitializeComponent();
    public string FileName => ((ViewModels.CreateFileDialogViewModel)DataContext).FileName;
}