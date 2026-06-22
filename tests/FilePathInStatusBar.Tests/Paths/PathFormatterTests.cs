using FilePathInStatusBar.Options;
using FilePathInStatusBar.Paths;

namespace FilePathInStatusBar.Tests.Paths;

public class PathFormatterTests
{
    private readonly GeneralOptions _general = new();
    private readonly FormattingOptions _formatting = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Format_NullOrEmpty_ReturnsEmpty(string? input)
        => Assert.Equal(string.Empty, PathFormatter.Format(input, _general, _formatting));

    [Fact]
    public void Format_FullPath_ReturnsFullPath()
    {
        _formatting.DisplayFormat = PathFormat.FullPath;
        Assert.Equal(@"C:\Users\test\file.cs", PathFormatter.Format(@"C:\Users\test\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_FileNameOnly_ReturnsNameWithoutExtension()
    {
        _formatting.DisplayFormat = PathFormat.FileNameOnly;
        Assert.Equal("file", PathFormatter.Format(@"C:\test\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_FileNameWithExtension()
    {
        _formatting.DisplayFormat = PathFormat.FileNameWithExtension;
        Assert.Equal("file.cs", PathFormatter.Format(@"C:\test\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_TrailingFolders_ReturnsLastNSegments()
    {
        _formatting.DisplayFormat = PathFormat.TrailingFolders;
        _formatting.TrailingFolderLevels = 2;
        Assert.Equal("project\\file.cs", PathFormatter.Format(@"C:\a\b\project\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_SeparatorForwardSlash()
    {
        _general.SeparatorStyle = SeparatorStyle.ForwardSlash;
        Assert.Equal("C:/Users/test/file.cs", PathFormatter.Format(@"C:\Users\test\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_SeparatorBackslash()
    {
        _general.SeparatorStyle = SeparatorStyle.Backslash;
        Assert.Equal(@"C:\Users\test\file.cs", PathFormatter.Format("C:/Users/test/file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_UppercaseDriveLetter()
    {
        _formatting.UppercaseDriveLetter = true;
        Assert.Equal(@"C:\test", PathFormatter.Format(@"c:\test", _general, _formatting));
    }

    [Fact]
    public void Format_StripExtension()
    {
        _formatting.ShowExtension = false;
        Assert.Equal(@"C:\test\file", PathFormatter.Format(@"C:\test\file.cs", _general, _formatting));
    }

    [Fact]
    public void Format_TruncateLongPaths()
    {
        _formatting.TruncateLongPaths = true;
        _formatting.MaxPathLength = 20;
        var result = PathFormatter.Format(@"C:\a\b\c\d\e\f\g\file.cs", _general, _formatting);
        Assert.True(result.Length <= 20);
        Assert.Contains("\u2026", result);
    }
}
