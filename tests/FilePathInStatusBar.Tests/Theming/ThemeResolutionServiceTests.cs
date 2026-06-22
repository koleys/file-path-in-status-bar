using FilePathInStatusBar.Theming;

namespace FilePathInStatusBar.Tests.Theming;

public class ThemeResolutionServiceTests
{
    public ThemeResolutionServiceTests() => ThemeResolutionService.Reset();

    [Fact]
    public void Instance_ReturnsSame() => Assert.Same(ThemeResolutionService.Instance, ThemeResolutionService.Instance);

    [Fact]
    public void DefaultColors_IsBlackOnWhite()
    {
        var c = ThemeResolutionService.Instance.CurrentColors;
        Assert.Equal(System.Windows.Media.Colors.Black, c.Foreground);
        Assert.Equal(System.Windows.Media.Colors.White, c.Background);
    }

    [Fact]
    public void Refresh_FiresColorsChanged()
    {
        var fired = false;
        ThemeResolutionService.Instance.ColorsChanged += (s, e) => fired = true;
        ThemeResolutionService.Instance.Refresh();
        Assert.True(fired);
    }
}
