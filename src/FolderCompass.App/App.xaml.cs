using FolderCompass.Services;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace FolderCompass;

public partial class App : Application
{
    private const string MutexName = "FolderCompass.SingleInstance.v1";
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, out bool createdNew);

        if (!createdNew)
        {
            // Вторая копия не нужна: сообщаем и корректно завершаемся.
            MessageBox.Show("FolderCompass уже запущен.", "FolderCompass",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        InitializeDatabase();
        LogService.Info("Application started");
    }

    private static void InitializeDatabase()
    {
        try
        {
            var store = new SqliteStore();
            using var connection = store.Open(); // схема создаётся/мигрирует внутри
        }
        catch (Exception ex)
        {
            LogService.Error("SQLite initialization failed", ex);
            MessageBox.Show(
                $"Не удалось инициализировать базу данных:{Environment.NewLine}{ex.Message}",
                "FolderCompass", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        LogService.Error("Unhandled UI exception", args.Exception);
        MessageBox.Show(
            $"Произошла непредвиденная ошибка. Подробности записаны в журнал.{Environment.NewLine}{args.Exception.Message}",
            "FolderCompass", MessageBoxButton.OK, MessageBoxImage.Error);
        args.Handled = true; // приложение выживает, ошибка залогирована
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
    {
        if (args.ExceptionObject is Exception ex)
            LogService.Error("Unhandled domain exception", ex);
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        LogService.Error("Unobserved task exception", args.Exception);
        args.SetObserved();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogService.Info("Application exited");
        if (_mutex is not null)
        {
            if (_mutex.WaitOne(TimeSpan.Zero))
                _mutex.ReleaseMutex();
            _mutex.Dispose();
        }
        base.OnExit(e);
    }
}