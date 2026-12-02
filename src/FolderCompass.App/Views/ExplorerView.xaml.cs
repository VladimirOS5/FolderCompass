using FolderCompass.Models;
using FolderCompass.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace FolderCompass.Views;

public partial class ExplorerView : UserControl
{
    public ExplorerView() => InitializeComponent();

    private void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is ExplorerViewModel vm && e.NewValue is FileSystemItem item)
            vm.SelectedItem = item;
    }

    private async void FolderTree_Expanded(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not TreeViewItem tvi) return;
        if (tvi.DataContext is not FileSystemItem node) return;
        if (DataContext is ExplorerViewModel vm)
            await vm.ExpandNodeAsync(node);
    }
}