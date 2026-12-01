namespace FilePathInStatusBar.Theming;

public class ThemeColors
{
    public System.Windows.Media.Color Foreground { get; }
    public System.Windows.Media.Color Background { get; }
    public System.Windows.Media.Color Border { get; }
    public System.Windows.Media.Color WindowText { get; }

    public ThemeColors(System.Windows.Media.Color foreground, System.Windows.Media.Color background, System.Windows.Media.Color border, System.Windows.Media.Color windowText)
    {
        Foreground = foreground; Background = background; Border = border; WindowText = windowText;
    }
}

public interface IThemeResolutionService
{
    ThemeColors CurrentColors { get; }
    double EnvironmentFontSize { get; }
    event EventHandler? ColorsChanged;
    void Refresh();
}

public class ThemeResolutionService : IThemeResolutionService
{
    private static ThemeResolutionService? _instance;
    public static ThemeResolutionService Instance => _instance ??= new ThemeResolutionService();
    private ThemeColors _currentColors;
    private double _fontSize;

    public event EventHandler? ColorsChanged;
    public ThemeColors CurrentColors => _currentColors;
    public double EnvironmentFontSize => _fontSize;

    public ThemeResolutionService()
    {
        _currentColors = GetDefaultColors();
        _fontSize = 12.0;
    }

    public virtual void Refresh()
    {
        _currentColors = ResolveCurrentColors();
        _fontSize = ResolveFontSize();
        ColorsChanged?.Invoke(this, EventArgs.Empty);
    }

    protected virtual ThemeColors ResolveCurrentColors() => GetDefaultColors();
    protected virtual double ResolveFontSize() => 12.0;

    public static ThemeColors GetDefaultColors() => new(
        System.Windows.Media.Colors.Black, System.Windows.Media.Colors.White,
        System.Windows.Media.Color.FromRgb(0xCC, 0xCC, 0xCC), System.Windows.Media.Colors.Black);

    public static void Reset() => _instance = null;
}
