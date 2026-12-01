using System.Globalization;
using System.IO;
using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Paths;

public static class PathFormatter
{
    public static string Format(string? filePath, GeneralOptions general, FormattingOptions formatting)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return string.Empty;
        var result = ApplyFormat(filePath!, formatting);
        result = ApplySeparator(result, general.SeparatorStyle);
        result = ApplyDriveCasing(result, formatting.UppercaseDriveLetter);
        if (!formatting.ShowExtension) result = StripExtension(result);
        if (formatting.TruncateLongPaths && result.Length > formatting.MaxPathLength)
            result = MiddleTruncate(result, formatting.MaxPathLength);
        return result;
    }

    public static string ApplyFormat(string filePath, FormattingOptions formatting) => formatting.DisplayFormat switch
    {
        PathFormat.FullPath => filePath,
        PathFormat.FileNameOnly => Path.GetFileNameWithoutExtension(filePath),
        PathFormat.FileNameWithExtension => Path.GetFileName(filePath),
        PathFormat.TrailingFolders => FormatTrailingFolders(filePath, formatting.TrailingFolderLevels),
        _ => filePath
    };

    public static string FormatTrailingFolders(string filePath, int levels)
    {
        if (levels <= 0) return filePath;
        var parts = filePath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length <= levels ? filePath : string.Join(Path.DirectorySeparatorChar.ToString(), parts.Skip(parts.Length - levels));
    }

    public static string ApplySeparator(string path, SeparatorStyle style)
    {
        var target = style == SeparatorStyle.ForwardSlash ? '/' : '\\';
        var unwanted = target == '/' ? '\\' : '/';
        if (path.Length >= 2 && char.IsLetter(path[0]) && path[1] == ':')
            return path[0] + ":" + path.Substring(2).Replace(unwanted, target);
        return path.Replace(unwanted, target);
    }

    public static string ApplyDriveCasing(string path, bool uppercase)
    {
        if (!uppercase) return path;
        if (path.Length >= 2 && char.IsLower(path[0]) && path[1] == ':')
            return char.ToUpper(path[0], CultureInfo.InvariantCulture) + path.Substring(1);
        return path;
    }

    public static string StripExtension(string path)
    {
        var ext = Path.GetExtension(path);
        return string.IsNullOrEmpty(ext) ? path : path.Substring(0, path.Length - ext.Length);
    }

    public static string MiddleTruncate(string path, int maxLength)
    {
        if (path.Length <= maxLength) return path;
        const string ellipsis = "\u2026";
        var available = maxLength - ellipsis.Length;
        var front = (available + 1) / 2;
        var back = available / 2;
        return path.Substring(0, front) + ellipsis + path.Substring(path.Length - back);
    }
}
