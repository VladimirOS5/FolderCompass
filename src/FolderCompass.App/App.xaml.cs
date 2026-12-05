using FolderCompass.Services;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace FolderCompass;

/// <summary>
/// Точка входа приложения.
/// Отвечает за:
///   - single-instance через именованный Mutex;
///   - глобальный перехват всех категорий исключений;
///   - инициализацию SQLite и схемы БД;
///   - применение сохранённой темы до показа окон;
///   - фоновый прогрев кэша папок Obsidian-vault.
/// </summary>
public partial class App : Application
{
    private const string MutexName = "FolderCompass.SingleInstance.v1";
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        // ===== Single-instance: вторая копия не запускается =====
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "FolderCompass уже запущен. Используйте существующее окно.",
                "FolderCompass",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        // ===== Глобальные обработчики: ни одна ошибка не роняет приложение молча =====
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        // ===== Последовательность инициализации =====
        var store = new SqliteStore();
        InitializeDatabase(store);   // 1) Схема БД должна быть готова
        ApplySavedTheme(store);      // 2) Читаем настройку theme и применяем
        WarmVaultCache(store);       // 3) В фоне прогреваем дерево папок vault

        LogService.Info("Application started");
    }

    /// <summary>Создаёт/обновляет схему SQLite. Ошибка не фатальна: приложение продолжит работу.</summary>
    private static void InitializeDatabase(SqliteStore store)
    {
        try
        {
            using var connection = store.Open();
            LogService.Info("SQLite initialized");
        }
        catch (Exception ex)
        {
            LogService.Error("SQLite initialization failed", ex);
            MessageBox.Show(
                $"Не удалось инициализировать базу данных:{Environment.NewLine}{ex.Message}",
                "FolderCompass",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    /// <summary>Применяет сохранённую тему. При ошибке оставляет светлую тему по умолчанию.</summary>
    private static void ApplySavedTheme(SqliteStore store)
    {
        try
        {
            var theme = new ObsidianService(store).GetSetting("theme");
            ThemeService.Apply(string.IsNullOrWhiteSpace(theme) ? ThemeService.Light : theme);
            LogService.Info($"Theme applied: {theme}");
        }
        catch (Exception ex)
        {
            LogService.Warn($"Theme apply failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Фоновый прогрев кэша папок vault при старте.
    /// Использует Task.Run, не блокирует UI-поток.
    /// </summary>
    private static void WarmVaultCache(SqliteStore store)
    {
        try
        {
            var vault = new ObsidianService(store).GetSetting("obsidian_vault_path");
            if (string.IsNullOrWhiteSpace(vault))
            {
                LogService.Info("Vault path not configured, cache warm-up skipped");
                return;
            }

            _ = VaultService.GetFolderTreeAsync(vault);
            LogService.Info($"Vault cache warm-up started for {vault}");
        }
        catch (Exception ex)
        {
            LogService.Warn($"Vault cache warm-up failed: {ex.Message}");
        }
    }

    // ===== Обработчики исключений =====

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        LogService.Error("Unhandled UI exception", args.Exception);
        MessageBox.Show(
            $"Произошла непредвиденная ошибка. Подробности записаны в журнал.{Environment.NewLine}{args.Exception.Message}",
            "FolderCompass",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        args.Handled = true; // Приложение продолжает работать
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
    {
        if (args.ExceptionObject is Exception ex)
            LogService.Error("Unhandled domain exception", ex);
        else
            LogService.Error($"Unhandled domain exception (non-Exception): {args.ExceptionObject}");
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        LogService.Error("Unobserved task exception", args.Exception);
        args.SetObserved(); // Помечаем как обработанное, не роняем процесс
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogService.Info("Application exited");

        if (_mutex is not null)
        {
            try
            {
                if (_mutex.WaitOne(TimeSpan.Zero))
                    _mutex.ReleaseMutex();
            }
            catch (Exception ex)
            {
                LogService.Warn($"Mutex release failed: {ex.Message}");
            }
            finally
            {
                _mutex.Dispose();
            }
        }

        base.OnExit(e);
    }
}