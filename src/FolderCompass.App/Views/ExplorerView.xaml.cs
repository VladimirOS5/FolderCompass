using FolderCompass.Models;
using FolderCompass.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace FolderCompass.Views;

public partial class ExplorerView : UserControl
{
    private bool _painting;
    private bool _paintValue;

    public ExplorerView() => InitializeComponent();

    private ExplorerViewModel? Vm => DataContext as ExplorerViewModel;

    private void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (Vm is not null && e.NewValue is FileSystemItem item)
            Vm.SelectedItem = item;
    }

    private async void FolderTree_Expanded(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not TreeViewItem tvi) return;
        if (tvi.DataContext is not FileSystemItem node) return;
        if (Vm is not null) await Vm.ExpandNodeAsync(node);
    }

    /// <summary>ПКМ: выделить элемент под курсором + показать контекстное меню.</summary>
    private void FolderTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not FileSystemItem item || Vm is null)
            return;

        Vm.SelectedItem = item;
        e.Handled = true;

        var menu = BuildContextMenu();
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    /// <summary>Начало «кисти»: ЛКМ по строке (кроме чекбоксов и стрелок) задаёт режим отметки.</summary>
    private void FolderTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is ButtonBase) return; // чекбокс/стрелка работают сами
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not FileSystemItem item) return;

        _painting = true;
        _paintValue = !item.IsChecked;
        item.IsChecked = _paintValue;
    }

    /// <summary>Ведение мышью: строки под курсором принимают режим кисти.</summary>
    private void FolderTree_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_painting || e.LeftButton != MouseButtonState.Pressed) return;
        if ((e.OriginalSource as FrameworkElement)?.DataContext is FileSystemItem item
            && item.IsChecked != _paintValue)
        {
            item.IsChecked = _paintValue;
        }
    }

    private void FolderTree_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _painting = false;

    private void FolderTree_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            Vm?.SelectAll();
            e.Handled = true;
        }
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();

        menu.Items.Add(MenuItem("Открыть", Menu_Open));
        menu.Items.Add(MenuItem("Открыть расположение", Menu_OpenLocation));
        menu.Items.Add(new Separator());

        var copy = new MenuItem { Header = "Копировать" };
        copy.Items.Add(MenuItem("копировать путь", Menu_CopyPath));
        copy.Items.Add(MenuItem("копировать название", Menu_CopyName));
        copy.Items.Add(MenuItem("копировать файл", Menu_CopyFile));
        menu.Items.Add(copy);

        menu.Items.Add(MenuItem("Вырезать", Menu_Cut));
        menu.Items.Add(MenuItem("Удалить (в корзину)", Menu_Delete));
        menu.Items.Add(new Separator());
        menu.Items.Add(MenuItem("📝 Сделать заметку в Obsidian", Menu_Obsidian));

        return menu;
    }

    private static MenuItem MenuItem(string header, RoutedEventHandler onClick)
    {
        var item = new MenuItem { Header = header };
        item.Click += onClick;
        return item;
    }

    private void Menu_Open(object sender, RoutedEventArgs e) => Vm?.OpenFile();
    private void Menu_OpenLocation(object sender, RoutedEventArgs e) => Vm?.OpenLocation();
    private void Menu_CopyPath(object sender, RoutedEventArgs e) => Vm?.CtxCopyPaths();
    private void Menu_CopyName(object sender, RoutedEventArgs e) => Vm?.CtxCopyNames();
    private void Menu_CopyFile(object sender, RoutedEventArgs e) => Vm?.CtxCopyFiles();
    private void Menu_Cut(object sender, RoutedEventArgs e) => Vm?.CtxCutFiles();
    private void Menu_Delete(object sender, RoutedEventArgs e) => Vm?.CtxDelete();
    private void Menu_Obsidian(object sender, RoutedEventArgs e) => Vm?.MakeObsidianNote();
}