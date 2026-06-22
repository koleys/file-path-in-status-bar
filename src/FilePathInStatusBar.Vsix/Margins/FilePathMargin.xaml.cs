using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualStudio.Text.Editor;
using FilePathInStatusBar.Options;
using FilePathInStatusBar.Paths;
using FilePathInStatusBar.Theming;
using FilePathInStatusBar.Logging;

namespace FilePathInStatusBar.Vsix.Margins;

public partial class FilePathMargin : UserControl, IWpfTextViewMargin
{
    private readonly IWpfTextViewHost _host;
    private readonly MarginSlot _slot;
    private readonly CancellationTokenSource _cts = new();
    private DateTime _lastRightClick = DateTime.MinValue;

    public FilePathMargin(IWpfTextViewHost host, MarginSlot slot)
    {
        InitializeComponent();
        _host = host;
        _slot = slot;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try { ApplyTheme(); RefreshPath(); OptionsService.Instance.Changed += OnOptionsChanged; OptionsService.Instance.SeparatorChanged += OnSeparatorChanged; }
        catch (Exception ex) { Logger.Instance.LogError(ex, "OnLoaded"); }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        try { _cts.Cancel(); OptionsService.Instance.Changed -= OnOptionsChanged; OptionsService.Instance.SeparatorChanged -= OnSeparatorChanged; }
        catch (Exception ex) { Logger.Instance.LogError(ex, "OnUnloaded"); }
    }

    private void ApplyTheme()
    {
        try
        {
            var colors = ThemeResolutionService.GetDefaultColors();
            RootBorder.Background = new System.Windows.Media.SolidColorBrush(colors.Background);
            PathTextBox.Foreground = new System.Windows.Media.SolidColorBrush(colors.Foreground);
            RootBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(colors.Border);
            RootBorder.BorderThickness = _slot == MarginSlot.Bottom ? new Thickness(0, 1, 0, 0) : new Thickness(0, 0, 0, 1);
        }
        catch (Exception ex) { Logger.Instance.LogError(ex, "ApplyTheme"); }
    }

    private void RefreshPath()
    {
        try
        {
            var options = OptionsService.Instance;
            var filePath = GetFilePath();
            if (string.IsNullOrEmpty(filePath))
            { PathTextBox.Text = options.Advanced.ShowPlaceholderForVirtualDocs ? options.Advanced.VirtualDocPlaceholder : string.Empty; return; }
            if (!options.Advanced.ShowInternalGeneratedPaths && InternalPathDetector.IsInternal(filePath, options.Advanced.InternalPathPrefixes))
            { PathTextBox.Text = options.Advanced.ShowPlaceholderForVirtualDocs ? options.Advanced.VirtualDocPlaceholder : string.Empty; return; }
            PathTextBox.Text = PathFormatter.Format(filePath, options.General, options.Formatting);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Logger.Instance.LogError(ex, "RefreshPath"); PathTextBox.Text = string.Empty; }
    }

    private string? GetFilePath()
    {
        try
        {
            if (_host.TextView.TextDataModel?.DocumentBuffer == null) return null;
            if (_host.TextView.TextDataModel.DocumentBuffer.Properties.TryGetProperty(typeof(Microsoft.VisualStudio.Text.ITextDocument), out Microsoft.VisualStudio.Text.ITextDocument? doc))
                return doc?.FilePath;
        }
        catch (Exception ex) { Logger.Instance.LogError(ex, "GetFilePath"); }
        return null;
    }

    private void OnOptionsChanged(object? sender, EventArgs e) { try { Dispatcher.BeginInvoke(new Action(RefreshPath)); } catch { } }
    private void OnSeparatorChanged(object? sender, EventArgs e) { try { Dispatcher.BeginInvoke(new Action(RefreshPath)); } catch { } }

    private void PathTextBox_KeyDown(object sender, KeyEventArgs e)
    { if (e.Key == Key.T) { OptionsService.Instance.ToggleSeparator(); e.Handled = true; } }

    private void PathTextBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { OpenContainingFolder(); e.Handled = true; }
        else if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) { ThemeResolutionService.Instance.Refresh(); ApplyTheme(); e.Handled = true; }
    }

    private void PathTextBox_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var now = DateTime.Now;
        if ((now - _lastRightClick).TotalMilliseconds < 500) { OpenContainingFolder(); e.Handled = true; _lastRightClick = DateTime.MinValue; }
        else _lastRightClick = now;
    }

    private void PathTextBox_MouseDoubleClick(object sender, MouseButtonEventArgs e) => OpenContainingFolder();

    private void OpenContainingFolder()
    {
        try
        {
            var filePath = GetFilePath();
            if (string.IsNullOrEmpty(filePath)) return;
            var fullPath = System.IO.Path.GetFullPath(filePath);
            var directory = System.IO.Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && System.IO.Directory.Exists(directory))
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"/select,\"{fullPath}\"", UseShellExecute = true });
        }
        catch (Exception ex) { Logger.Instance.LogError(ex, "OpenContainingFolder"); }
    }

    public FrameworkElement VisualElement => this;
    public double MarginSize => ActualHeight > 0 ? ActualHeight : 20;
    public bool Enabled => true;
    public ITextViewMargin? GetTextViewMargin(string marginName) => marginName == "FilePathMargin" ? this : null;
    public void Dispose() { GC.SuppressFinalize(this); _cts.Cancel(); _cts.Dispose(); }
}
