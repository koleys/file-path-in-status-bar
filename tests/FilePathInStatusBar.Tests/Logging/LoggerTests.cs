using FilePathInStatusBar.Logging;

namespace FilePathInStatusBar.Tests.Logging;

public class LoggerTests : IDisposable
{
    private readonly string _logPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"test_{Guid.NewGuid():N}.log");
    private readonly Logger _logger;

    public LoggerTests()
    {
        _logger = new Logger(_logPath);
        _logger.SetEnabled(true);
        Logger.Reset();
    }

    public void Dispose()
    {
        if (System.IO.File.Exists(_logPath)) System.IO.File.Delete(_logPath);
        Logger.Reset();
    }

    [Fact]
    public void LogError_WritesToFile()
    {
        _logger.LogError(new InvalidOperationException("test"), "msg");
        Assert.Contains("msg", System.IO.File.ReadAllText(_logPath));
    }

    [Fact]
    public void LogWarning_WritesToFile()
    {
        _logger.LogWarning("warn");
        Assert.Contains("warn", System.IO.File.ReadAllText(_logPath));
    }

    [Fact]
    public void LogInfo_WritesToFile()
    {
        _logger.LogInfo("info");
        Assert.Contains("info", System.IO.File.ReadAllText(_logPath));
    }

    [Fact]
    public void Disabled_DoesNotWrite()
    {
        _logger.SetEnabled(false);
        _logger.LogError(new Exception("nope"));
        Assert.False(System.IO.File.Exists(_logPath));
    }

    [Fact]
    public void Instance_ReturnsSame() => Assert.Same(Logger.Instance, Logger.Instance);
}
