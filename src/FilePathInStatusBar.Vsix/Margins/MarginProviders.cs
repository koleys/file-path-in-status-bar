using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Vsix.Margins;

[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathBottomMargin")]
[Order(Before = PredefinedMarginNames.HorizontalScrollBar)]
[MarginContainer(PredefinedMarginNames.Bottom)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathBottomMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin? CreateMargin(IWpfTextViewHost wpfTextViewHost, IWpfTextViewMargin marginContainer)
        => OptionsService.Instance.General.MarginPlacement == MarginSlot.Bottom ? new FilePathMargin(wpfTextViewHost, MarginSlot.Bottom) : null;
}

[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathTopMargin")]
[Order(After = PredefinedMarginNames.Top)]
[MarginContainer(PredefinedMarginNames.Top)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathTopMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin? CreateMargin(IWpfTextViewHost wpfTextViewHost, IWpfTextViewMargin marginContainer)
        => OptionsService.Instance.General.MarginPlacement == MarginSlot.Top ? new FilePathMargin(wpfTextViewHost, MarginSlot.Top) : null;
}

[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathZoomMargin")]
[Order(Before = PredefinedMarginNames.ZoomControl)]
[MarginContainer(PredefinedMarginNames.BottomControl)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathZoomMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin? CreateMargin(IWpfTextViewHost wpfTextViewHost, IWpfTextViewMargin marginContainer)
        => OptionsService.Instance.General.MarginPlacement == MarginSlot.BottomControl ? new FilePathMargin(wpfTextViewHost, MarginSlot.BottomControl) : null;
}

[Export(typeof(IWpfTextViewCreationListener))]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathTextViewCreationListener : IWpfTextViewCreationListener
{
    public void TextViewCreated(IWpfTextView textView) { }
}
