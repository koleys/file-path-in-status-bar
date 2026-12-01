namespace FilePathInStatusBar.Options;

public class AllOptions
{
    public GeneralOptions General { get; set; } = new();
    public FormattingOptions Formatting { get; set; } = new();
    public AdvancedOptions Advanced { get; set; } = new();
}
