using System.Windows;

namespace FolderCompass.Views;

public partial class ObsidianScopeDialog : Window
{
    public ObsidianScopeDialog() => InitializeComponent();

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}