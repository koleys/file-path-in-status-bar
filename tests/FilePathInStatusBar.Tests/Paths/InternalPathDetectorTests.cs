using FilePathInStatusBar.Paths;

namespace FilePathInStatusBar.Tests.Paths;

public class InternalPathDetectorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsInternal_NullOrEmpty_ReturnsTrue(string? input)
        => Assert.True(InternalPathDetector.IsInternal(input));

    [Fact]
    public void IsInternal_NormalFile_ReturnsFalse()
        => Assert.False(InternalPathDetector.IsInternal(@"C:\Users\test\file.cs"));

    [Theory]
    [InlineData("untitled:Untitled-1")]
    [InlineData("virtual:some-doc")]
    [InlineData("git:diff")]
    [InlineData("squiggle:diag")]
    public void IsInternal_VirtualDocuments_ReturnsTrue(string path)
        => Assert.True(InternalPathDetector.IsInternal(path));

    [Fact]
    public void IsInternal_CopilotPath_ReturnsTrue()
        => Assert.True(InternalPathDetector.IsInternal(@"C:\Users\temp\Copilot\file.cs"));

    [Fact]
    public void IsInternal_TempTxtNotCopilot_ReturnsFalse()
        => Assert.False(InternalPathDetector.IsInternal(@"C:\Users\temp\Temp.txt"));

    [Fact]
    public void IsInternal_WithMatchingPrefix_ReturnsTrue()
        => Assert.True(InternalPathDetector.IsInternal(@"C:\Custom\file.cs", new[] { @"C:\Custom" }));

    [Fact]
    public void IsInternal_WithNonMatchingPrefix_ReturnsFalse()
        => Assert.False(InternalPathDetector.IsInternal(@"C:\Other\file.cs", new[] { @"C:\Custom" }));
}
