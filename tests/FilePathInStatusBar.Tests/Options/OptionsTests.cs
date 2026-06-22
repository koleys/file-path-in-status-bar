using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Tests.Options;

public class GeneralOptionsTests
{
    [Fact]
    public void DefaultPlacement_IsBottom()
    {
        var options = new GeneralOptions();
        Assert.Equal(MarginSlot.Bottom, options.MarginPlacement);
    }

    [Fact]
    public void DefaultAlignment_IsLeft()
    {
        var options = new GeneralOptions();
        Assert.Equal(System.Windows.HorizontalAlignment.Left, options.MarginAlignment);
    }

    [Fact]
    public void DefaultSeparator_IsBackslash()
    {
        var options = new GeneralOptions();
        Assert.Equal(SeparatorStyle.Backslash, options.SeparatorStyle);
    }

    [Fact]
    public void DefaultShowTooltip_IsTrue()
    {
        var options = new GeneralOptions();
        Assert.True(options.ShowTooltipOnTruncate);
    }

    [Fact]
    public void Properties_CanBeSet()
    {
        var options = new GeneralOptions
        {
            MarginPlacement = MarginSlot.BottomControl,
            MarginAlignment = System.Windows.HorizontalAlignment.Center,
            SeparatorStyle = SeparatorStyle.ForwardSlash,
            ShowTooltipOnTruncate = false
        };

        Assert.Equal(MarginSlot.BottomControl, options.MarginPlacement);
        Assert.Equal(System.Windows.HorizontalAlignment.Center, options.MarginAlignment);
        Assert.Equal(SeparatorStyle.ForwardSlash, options.SeparatorStyle);
        Assert.False(options.ShowTooltipOnTruncate);
    }
}

public class FormattingOptionsTests
{
    [Fact]
    public void DefaultDisplayFormat_IsFullPath()
    {
        var options = new FormattingOptions();
        Assert.Equal(PathFormat.FullPath, options.DisplayFormat);
    }

    [Fact]
    public void DefaultTrailingFolderLevels_Is2()
    {
        var options = new FormattingOptions();
        Assert.Equal(2, options.TrailingFolderLevels);
    }

    [Fact]
    public void DefaultUppercaseDriveLetter_IsTrue()
    {
        var options = new FormattingOptions();
        Assert.True(options.UppercaseDriveLetter);
    }

    [Fact]
    public void DefaultShowExtension_IsTrue()
    {
        var options = new FormattingOptions();
        Assert.True(options.ShowExtension);
    }

    [Fact]
    public void DefaultTruncateLongPaths_IsFalse()
    {
        var options = new FormattingOptions();
        Assert.False(options.TruncateLongPaths);
    }

    [Fact]
    public void DefaultMaxPathLength_Is200()
    {
        var options = new FormattingOptions();
        Assert.Equal(200, options.MaxPathLength);
    }

    [Fact]
    public void DefaultFontSizeScale_Is1()
    {
        var options = new FormattingOptions();
        Assert.Equal(1.0, options.FontSizeScale);
    }
}

public class AdvancedOptionsTests
{
    [Fact]
    public void DefaultShowInternalGeneratedPaths_IsFalse()
    {
        var options = new AdvancedOptions();
        Assert.False(options.ShowInternalGeneratedPaths);
    }

    [Fact]
    public void DefaultInternalPathPrefixes_IsEmpty()
    {
        var options = new AdvancedOptions();
        Assert.NotNull(options.InternalPathPrefixes);
        Assert.Empty(options.InternalPathPrefixes);
    }

    [Fact]
    public void DefaultShowPlaceholder_IsTrue()
    {
        var options = new AdvancedOptions();
        Assert.True(options.ShowPlaceholderForVirtualDocs);
    }

    [Fact]
    public void DefaultPlaceholderText()
    {
        var options = new AdvancedOptions();
        Assert.Equal("(no file)", options.VirtualDocPlaceholder);
    }

    [Fact]
    public void DefaultEnableDiagnosticLogging_IsFalse()
    {
        var options = new AdvancedOptions();
        Assert.False(options.EnableDiagnosticLogging);
    }

    [Fact]
    public void Properties_CanBeSet()
    {
        var options = new AdvancedOptions
        {
            ShowInternalGeneratedPaths = true,
            InternalPathPrefixes = new[] { @"C:\A", @"C:\B" },
            ShowPlaceholderForVirtualDocs = false,
            VirtualDocPlaceholder = "N/A",
            EnableDiagnosticLogging = true
        };

        Assert.True(options.ShowInternalGeneratedPaths);
        Assert.Equal(2, options.InternalPathPrefixes.Length);
        Assert.False(options.ShowPlaceholderForVirtualDocs);
        Assert.Equal("N/A", options.VirtualDocPlaceholder);
        Assert.True(options.EnableDiagnosticLogging);
    }
}
