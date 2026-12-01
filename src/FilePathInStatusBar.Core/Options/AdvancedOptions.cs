namespace FilePathInStatusBar.Options;

public class AdvancedOptions
{
    public bool ShowInternalGeneratedPaths { get; set; }
    public string[] InternalPathPrefixes { get; set; } = Array.Empty<string>();
    public bool ShowPlaceholderForVirtualDocs { get; set; } = true;
    public string VirtualDocPlaceholder { get; set; } = "(no file)";
    public bool EnableDiagnosticLogging { get; set; }
}
