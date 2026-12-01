namespace FilePathInStatusBar.Logging;

public interface ILogger
{
    void LogError(Exception ex, string? message = null);
    void LogWarning(string message);
    void LogInfo(string message);
}

public class Logger : ILogger
{
    private static Logger? _instance;
    public static Logger Instance => _instance ??= new Logger();
    private readonly string _logFilePath;
    private readonly object _lock = new();
    private bool _enabled;

    public Logger() : this(null) { }

    public Logger(string? logFilePath)
    {
        _logFilePath = logFilePath ?? System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FilePathInStatusBar.log");
    }

    public void SetEnabled(bool enabled) => _enabled = enabled;

    public void LogError(Exception ex, string? message = null)
    {
        if (!_enabled) return;
        try { WriteToFile(FormatEntry("ERROR", message ?? ex.Message, ex)); }
        catch { }
    }

    public void LogWarning(string message)
    {
        if (!_enabled) return;
        try { WriteToFile(FormatEntry("WARN", message)); }
        catch { }
    }

    public void LogInfo(string message)
    {
        if (!_enabled) return;
        try { WriteToFile(FormatEntry("INFO", message)); }
        catch { }
    }

    private static string FormatEntry(string level, string message, Exception? ex = null)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);
        var entry = $"[{timestamp}] [{level}] {message}";
        if (ex != null)
        {
            entry += Environment.NewLine + $"  Type: {ex.GetType().Name}" + Environment.NewLine + $"  Message: {ex.Message}";
            if (ex.StackTrace != null) entry += Environment.NewLine + $"  StackTrace: {ex.StackTrace}";
        }
        return entry + Environment.NewLine;
    }

    private void WriteToFile(string entry)
    {
        lock (_lock) { System.IO.File.AppendAllText(_logFilePath, entry); }
    }

    public static void Reset() => _instance = null;
}
