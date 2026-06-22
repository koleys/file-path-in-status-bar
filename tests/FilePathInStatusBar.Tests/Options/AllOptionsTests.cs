using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Tests.Options;

public class AllOptionsTests
{
    [Fact]
    public void DefaultConstructor_InitializesAllSections()
    {
        var options = new AllOptions();
        Assert.NotNull(options.General);
        Assert.NotNull(options.Formatting);
        Assert.NotNull(options.Advanced);
    }

    [Fact]
    public void General_DefaultValues()
    {
        var options = new AllOptions();
        Assert.Equal(MarginSlot.Bottom, options.General.MarginPlacement);
        Assert.Equal(SeparatorStyle.Backslash, options.General.SeparatorStyle);
        Assert.True(options.General.ShowTooltipOnTruncate);
    }

    [Fact]
    public void Formatting_DefaultValues()
    {
        var options = new AllOptions();
        Assert.Equal(PathFormat.FullPath, options.Formatting.DisplayFormat);
        Assert.Equal(2, options.Formatting.TrailingFolderLevels);
        Assert.True(options.Formatting.UppercaseDriveLetter);
        Assert.True(options.Formatting.ShowExtension);
        Assert.False(options.Formatting.TruncateLongPaths);
        Assert.Equal(200, options.Formatting.MaxPathLength);
        Assert.Equal(1.0, options.Formatting.FontSizeScale);
    }

    [Fact]
    public void Advanced_DefaultValues()
    {
        var options = new AllOptions();
        Assert.False(options.Advanced.ShowInternalGeneratedPaths);
        Assert.NotNull(options.Advanced.InternalPathPrefixes);
        Assert.Empty(options.Advanced.InternalPathPrefixes);
        Assert.True(options.Advanced.ShowPlaceholderForVirtualDocs);
        Assert.Equal("(no file)", options.Advanced.VirtualDocPlaceholder);
        Assert.False(options.Advanced.EnableDiagnosticLogging);
    }
}
