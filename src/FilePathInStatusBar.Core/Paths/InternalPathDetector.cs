using System.IO;

namespace FilePathInStatusBar.Paths;

public static class InternalPathDetector
{
    public static bool IsInternal(string? filePath, string[]? internalPrefixes = null)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return true;
        if (IsVirtualDocument(filePath)) return true;
        if (internalPrefixes != null && MatchesAnyPrefix(filePath, internalPrefixes)) return true;
        if (IsCopilotTempFile(filePath)) return true;
        return false;
    }

    public static bool IsVirtualDocument(string? filePath)
    {
        if (filePath == null) return false;
        return filePath.StartsWith("untitled:", StringComparison.OrdinalIgnoreCase)
            || filePath.StartsWith("virtual:", StringComparison.OrdinalIgnoreCase)
            || filePath.StartsWith("git:", StringComparison.OrdinalIgnoreCase)
            || filePath.StartsWith("squiggle:", StringComparison.OrdinalIgnoreCase);
    }

    public static bool MatchesAnyPrefix(string? filePath, string[] prefixes)
    {
        if (filePath == null) return false;
        var expanded = ExpandEnvironmentVariables(filePath);
        foreach (var prefix in prefixes)
            if (expanded.StartsWith(ExpandEnvironmentVariables(prefix), StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static bool IsCopilotTempFile(string? filePath)
    {
        if (filePath == null) return false;
        return filePath.IndexOf("Copilot", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static string ExpandEnvironmentVariables(string path)
    {
        try { return Environment.ExpandEnvironmentVariables(path); }
        catch { return path; }
    }
}
