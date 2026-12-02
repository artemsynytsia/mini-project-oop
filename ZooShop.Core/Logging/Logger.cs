namespace ZooShop.Core.Logging;

/// <summary>
/// Простий журнал у текстовому файлі. Формат рядка:
/// 2026-12-01 18:30:12 [INFO] Повідомлення
/// </summary>
public static class Logger
{
    public static string FilePath { get; set; } = Path.Combine("logs", "zooshop.log");

    public static void Info(string message) => Write("INFO", message);

    public static void Warning(string message) => Write("WARNING", message);

    public static void Error(string message, Exception ex) =>
        Write("ERROR", $"{message} | {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
            File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // помилка запису журналу не повинна зупиняти програму
        }
    }
}
