namespace FilePathInStatusBar.Options;

public class GeneralOptions
{
    public MarginSlot MarginPlacement { get; set; } = MarginSlot.Bottom;
    public System.Windows.HorizontalAlignment MarginAlignment { get; set; } = System.Windows.HorizontalAlignment.Left;
    public SeparatorStyle SeparatorStyle { get; set; } = SeparatorStyle.Backslash;
    public bool ShowTooltipOnTruncate { get; set; } = true;
}
