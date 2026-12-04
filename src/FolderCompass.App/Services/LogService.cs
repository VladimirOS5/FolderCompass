using System.IO;

namespace FolderCompass.Services;

/// <summary>
/// Минималистичный потокобезопасный файловый журнал.
/// Файл на сутки: fc-yyyy-MM-dd.log. Исключения внутри журнала подавляются.
/// </summary>
public static class LogService
{
    private static readonly object Sync = new();

    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FolderCompass", "logs");

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message} :: {exception}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogDir);
                var file = Path.Combine(LogDir, $"fc-{DateTime.Now:yyyy-MM-dd}.log");
                File.AppendAllText(file,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Журнал не имеет права быть причиной падения приложения.
        }
    }
}