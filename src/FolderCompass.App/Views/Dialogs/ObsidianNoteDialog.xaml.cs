using System.Windows;

namespace FolderCompass.Views;

public partial class ObsidianNoteDialog : Window
{
    public ObsidianNoteDialog() => InitializeComponent();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}