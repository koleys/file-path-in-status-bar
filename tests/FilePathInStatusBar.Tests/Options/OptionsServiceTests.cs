using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Tests.Options;

public class OptionsServiceTests
{
    public OptionsServiceTests() => OptionsService.Reset();

    [Fact]
    public void Instance_ReturnsSameInstance() => Assert.Same(OptionsService.Instance, OptionsService.Instance);

    [Fact]
    public void Reset_CreatesNewInstance()
    {
        var first = OptionsService.Instance;
        OptionsService.Reset();
        Assert.NotSame(first, OptionsService.Instance);
    }

    [Fact]
    public void ToggleSeparator_Switches() => OptionsService.Instance.ToggleSeparator();

    [Fact]
    public void Changed_FiresOnGeneralChange()
    {
        var fired = false;
        OptionsService.Instance.Changed += (s, e) => fired = true;
        OptionsService.Instance.General = new GeneralOptions();
        Assert.True(fired);
    }

    [Fact]
    public void LoadFrom_SetsAll()
    {
        OptionsService.Instance.LoadFrom(new AllOptions
        {
            General = new GeneralOptions { MarginPlacement = MarginSlot.Top },
            Formatting = new FormattingOptions { DisplayFormat = PathFormat.FileNameOnly },
            Advanced = new AdvancedOptions { EnableDiagnosticLogging = true }
        });
        Assert.Equal(MarginSlot.Top, OptionsService.Instance.General.MarginPlacement);
        Assert.Equal(PathFormat.FileNameOnly, OptionsService.Instance.Formatting.DisplayFormat);
        Assert.True(OptionsService.Instance.Advanced.EnableDiagnosticLogging);
    }
}
