namespace FilePathInStatusBar.Options;

public class OptionsService
{
    private static OptionsService? _instance;
    public static OptionsService Instance => _instance ??= new OptionsService();

    private GeneralOptions _general = new();
    private FormattingOptions _formatting = new();
    private AdvancedOptions _advanced = new();

    public event EventHandler? Changed;
    public event EventHandler? SeparatorChanged;

    public GeneralOptions General
    {
        get => _general;
        set { _general = value; RaiseChanged(); }
    }

    public FormattingOptions Formatting
    {
        get => _formatting;
        set { _formatting = value; RaiseChanged(); }
    }

    public AdvancedOptions Advanced
    {
        get => _advanced;
        set { _advanced = value; RaiseChanged(); }
    }

    public void ToggleSeparator()
    {
        General.SeparatorStyle = General.SeparatorStyle == SeparatorStyle.Backslash
            ? SeparatorStyle.ForwardSlash
            : SeparatorStyle.Backslash;
        SeparatorChanged?.Invoke(this, EventArgs.Empty);
        RaiseChanged();
    }

    public void LoadFrom(AllOptions options)
    {
        _general = options.General;
        _formatting = options.Formatting;
        _advanced = options.Advanced;
        RaiseChanged();
    }

    public AllOptions ToAllOptions() => new()
    {
        General = _general,
        Formatting = _formatting,
        Advanced = _advanced
    };

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public static void Reset() => _instance = null;
}
