namespace FilePathInStatusBar.Options;

public class FormattingOptions
{
    public PathFormat DisplayFormat { get; set; } = PathFormat.FullPath;
    public int TrailingFolderLevels { get; set; } = 2;
    public bool UppercaseDriveLetter { get; set; } = true;
    public bool ShowExtension { get; set; } = true;
    public bool TruncateLongPaths { get; set; }
    public int MaxPathLength { get; set; } = 200;
    public double FontSizeScale { get; set; } = 1.0;
}
