using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Vsix;

[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideAutoLoad(Microsoft.VisualStudio.Shell.Interop.UIContextGuids.NoSolution, Microsoft.VisualStudio.Shell.PackageAutoLoadFlags.BackgroundLoad)]
[ProvideAutoLoad(Microsoft.VisualStudio.Shell.Interop.UIContextGuids.SolutionExists, Microsoft.VisualStudio.Shell.PackageAutoLoadFlags.BackgroundLoad)]
[ProvideOptionPage(typeof(Options.GeneralOptionsDialogPage), "File Path in Status Bar", "General", 0, 0, true)]
[ProvideOptionPage(typeof(Options.FormattingOptionsDialogPage), "File Path in Status Bar", "Formatting", 0, 0, true)]
[ProvideOptionPage(typeof(Options.AdvancedOptionsDialogPage), "File Path in Status Bar", "Advanced", 0, 0, true)]
[Guid(PackageGuidString)]
internal sealed class FilePathInStatusBarPackage : AsyncPackage
{
    public const string PackageGuidString = "f9b7d2a1-4c3e-4a6b-9d1f-2e8c5a7b3d09";

    protected override async System.Threading.Tasks.Task InitializeAsync(System.Threading.CancellationToken ct, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(ct);
        var general = (Options.GeneralOptionsDialogPage)GetDialogPage(typeof(Options.GeneralOptionsDialogPage));
        var formatting = (Options.FormattingOptionsDialogPage)GetDialogPage(typeof(Options.FormattingOptionsDialogPage));
        var advanced = (Options.AdvancedOptionsDialogPage)GetDialogPage(typeof(Options.AdvancedOptionsDialogPage));
        OptionsService.Instance.LoadFrom(new AllOptions
        {
            General = general.ToOptions(),
            Formatting = formatting.ToOptions(),
            Advanced = advanced.ToOptions()
        });
    }
}
