using FolderCompass.Models;
using FolderCompass.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace FolderCompass.Views;

public partial class ObsidianNoteDialog : Window
{
    public ObsidianNoteDialog() => InitializeComponent();

    private void VaultTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is ObsidianNoteDialogViewModel vm && e.NewValue is FileSystemItem folder)
            vm.SetDestination(folder);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}