using System.ComponentModel;
using Microsoft.VisualStudio.Shell;
using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Vsix.Options;

internal sealed class GeneralOptionsDialogPage : DialogPage
{
    private MarginSlot _placement = MarginSlot.Bottom;
    [Category("Layout")]
    [DisplayName("Margin placement")]
    [Description("Where to render the file path: Top, Bottom, or Near Zoom Control.")]
    public MarginSlot MarginPlacement { get => _placement; set => _placement = value; }

    private SeparatorStyle _separator = SeparatorStyle.Backslash;
    [Category("Display")]
    [DisplayName("Separator character")]
    [Description("Directory separator: Backslash or Forward Slash.")]
    public SeparatorStyle SeparatorStyle { get => _separator; set => _separator = value; }

    public GeneralOptions ToOptions() => new() { MarginPlacement = MarginPlacement, SeparatorStyle = SeparatorStyle };

    protected override void OnApply(PageApplyEventArgs e) { base.OnApply(e); OptionsService.Instance.General = ToOptions(); }
}

internal sealed class FormattingOptionsDialogPage : DialogPage
{
    private PathFormat _displayFormat = PathFormat.FullPath;
    [Category("Formatting")]
    [DisplayName("Path display format")]
    public PathFormat DisplayFormat { get => _displayFormat; set => _displayFormat = value; }

    private int _trailingFolderLevels = 2;
    [Category("Formatting")]
    [DisplayName("Trailing folder levels")]
    public int TrailingFolderLevels { get => _trailingFolderLevels; set => _trailingFolderLevels = Math.Max(1, Math.Min(10, value)); }

    private bool _uppercaseDriveLetter = true;
    [Category("Formatting")]
    [DisplayName("Uppercase drive letter")]
    public bool UppercaseDriveLetter { get => _uppercaseDriveLetter; set => _uppercaseDriveLetter = value; }

    private bool _showExtension = true;
    [Category("Formatting")]
    [DisplayName("Show file extension")]
    public bool ShowExtension { get => _showExtension; set => _showExtension = value; }

    public FormattingOptions ToOptions() => new()
    {
        DisplayFormat = DisplayFormat, TrailingFolderLevels = TrailingFolderLevels,
        UppercaseDriveLetter = UppercaseDriveLetter, ShowExtension = ShowExtension
    };

    protected override void OnApply(PageApplyEventArgs e) { base.OnApply(e); OptionsService.Instance.Formatting = ToOptions(); }
}

internal sealed class AdvancedOptionsDialogPage : DialogPage
{
    private bool _showPlaceholder = true;
    [Category("Advanced")]
    [DisplayName("Show placeholder for virtual docs")]
    public bool ShowPlaceholderForVirtualDocs { get => _showPlaceholder; set => _showPlaceholder = value; }

    private string _virtualDocPlaceholder = "(no file)";
    [Category("Advanced")]
    [DisplayName("Virtual document placeholder")]
    public string VirtualDocPlaceholder { get => _virtualDocPlaceholder; set => _virtualDocPlaceholder = value ?? "(no file)"; }

    private bool _enableDiagnosticLogging;
    [Category("Advanced")]
    [DisplayName("Enable diagnostic logging")]
    public bool EnableDiagnosticLogging { get => _enableDiagnosticLogging; set => _enableDiagnosticLogging = value; }

    public AdvancedOptions ToOptions() => new()
    {
        ShowPlaceholderForVirtualDocs = ShowPlaceholderForVirtualDocs,
        VirtualDocPlaceholder = VirtualDocPlaceholder,
        EnableDiagnosticLogging = EnableDiagnosticLogging
    };

    protected override void OnApply(PageApplyEventArgs e) { base.OnApply(e); OptionsService.Instance.Advanced = ToOptions(); }
}
