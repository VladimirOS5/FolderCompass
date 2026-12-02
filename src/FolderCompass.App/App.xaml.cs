using FolderCompass.Services;
using System.Windows;

namespace FolderCompass;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var store = new SqliteStore();
            using var conn = store.Open(); // создаёт схему
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось инициализировать БД: {ex.Message}",
                "FolderCompass", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}