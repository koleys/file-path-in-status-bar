# Architecture & Technical Specification: File Path in Status Bar

> **Single Source of Truth** for code-generation LLMs building the `file-path-in-status-bar` Visual Studio extension.
>
> | Field | Value |
> |---|---|
> | Internal Identifier | `file-path-in-status-bar` |
> | Extension Type | Visual Studio IDE Extension (VSIX) — **NOT** VS Code |
> | Target Hosts | Visual Studio 2017, 2019, 2022, 2026 · SQL Server Management Studio (SSMS) 21, 22 |
> | Reference Marketplace Item | ShemeerNS.FilePathOnFooter |
> | License Model | 100% Free, Open-Source replacement (no trial expiry) |
> | Minimum SDK | Microsoft.VisualStudio.SDK (multi-targeted via `lib/` convention) |
> | UI Framework | WPF (Windows Presentation Foundation) hosted inside the editor margin |
>
> This document is exhaustive. Where the reference extension omits detail, the spec below provides the production-grade, best-practice implementation. All class names, namespaces, and signatures herein are normative — code-generation LLMs MUST implement them verbatim unless instructed otherwise.

---

## TABLE OF CONTENTS

**PART 1 — PRODUCT SPECIFICATION DOCUMENT**
1. Core Functional Requirements
   1.1 UI Location Injections
   1.2 Interactivity & Click Behaviors
   1.3 Hotkeys & Keyboard Hooks
   1.4 Path Parsing & Configurations
   1.5 Theme & Font Resilience
   1.6 Edge Cases & Exception Exclusions
2. Technical Architecture & API Mapping
   2.1 Editor Viewport Lifecycle Hooks
   2.2 Margin Container & Layout Injection
   2.3 Persistence Layer (DialogPage)
   2.4 Theme & Font Resolution Pipeline
   2.5 Thread-Safety & Concurrency Model
3. Configuration Surface (Tools → Options → File Path in Status Bar)
4. Non-Functional Requirements

**PART 2 — STEP-BY-STEP IMPLEMENTATION PLAN FOR CODING LLMs**
- Phase 1: Multi-Target VSIX Setup & Manifest
- Phase 2: Configuration Mapping (`OptionsPage.cs`)
- Phase 3: The Interactive WPF Margin Control
- Phase 4: Workspace Viewport Provider
- Phase 5: Thread-Safe Exception Handling & Edge Cases
- Phase 6: Build, Pack & Publish

**APPENDICES**
- A. Namespace & File Map
- B. VSIX Manifest Template
- C. AsyncPackage Registration Snippets
- D. Theme Color Token Reference
- E. Glossary

---

# PART 1 — PRODUCT SPECIFICATION DOCUMENT

## 1. Core Functional Requirements

The extension renders the absolute file path of the currently focused document text view into a dedicated margin control injected at a configurable edge of the Visual Studio code editor surface. The margin must be interactive, theme-aware, font-resilient, and robust against virtual/generated documents.

### 1.1 UI Location Injections

The control MUST be injectable into one of three margin slots, selected by the user via **Tools → Options → File Path in Status Bar → General → Margin Placement**.

| Slot Key | DisplayName | Native Position | Implementation Note |
|---|---|---|---|
| `Top` | Top | Above the first text view line, spanning the full editor width | Registered via `Order` attribute placing it before `PredefinedMarginRoles.Top` |
| `Bottom` | Bottom | Below the last text view line, full editor width | Registered after `PredefinedMarginRoles.Bottom` |
| `BottomControl` | Near Zoom Control | Right-aligned inside the bottom horizontal margin row, adjacent to the Zoom Control | Composed inside the `PredefinedMarginNames.ZoomControl` margin as a child |

**Requirements:**

- Only ONE slot is active at a time. Switching the slot via Options requires a reopen of affected text views (the provider re-evaluates on next `TextViewCreated`).
- The `BottomControl` variant MUST right-align the path text and truncate with ellipsis (`TextTrimming="CharacterEllipsis"`) to avoid overlapping the native zoom dropdown.
- The `Top`/`Bottom` variants span the full viewport width and left-align the path text.
- Margin height MUST auto-fit the Environment Font line height (see §1.5).

### 1.2 Interactivity & Click Behaviors

All mouse interactions operate on the path text element. Behaviors are layered; precedence is resolved in the order listed.

| Trigger | Action | Implementation Hint |
|---|---|---|
| `Ctrl + Left Click` | Open the active file's containing folder in Windows File Explorer with the file selected | `Process.Start("explorer.exe", $"/select,\"{path}\"")`; requires UI thread via `ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync()` |
| `Double Right Click` | Same as above — open containing folder | Detect via `PreviewMouseRightButtonDown` timestamp delta < `SystemInformation.DoubleClickTime` |
| `Single Right Click` | Copy the full file path to the system clipboard | `Clipboard.SetText(path);` wrapped in `try/catch` (external process lock) |
| `Left Click` (single) | Place caret into the TextBlock for text editing/selection | Native `TextBox`/`RichTextBox` selection behavior; the path is read-only but selectable |
| `Drag Selection` / multi `Left Click` | Select a partial sub-string of the path for manual copy | Use a `TextBox` with `IsReadOnly="True"` and `Cursor="IBeam"` |
| `Alt + Click` | Force an on-demand theme refresh of the margin (re-read VS theme tokens, re-apply brush) | Triggers `IThemeResolutionService.RefreshAsync()` |

**Notes:**

- `Ctrl + Left Click` and `Double Right Click` MUST be no-ops when the document is virtual/untitled (no file path). In that case the path label displays a configurable placeholder (default: `"(no file)"`).
- Clipboard operations MUST catch `ExternalException` (Clipboard locked by another process) and log silently rather than surfacing a modal error.

### 1.3 Hotkeys & Keyboard Hooks

When the path margin has keyboard focus, the following keystrokes are recognized:

| Key | Action |
|---|---|
| `T` | Toggle the directory separator character between `\` (Windows) and `/` (Unix). The toggle is persistent (saved to Options) and immediately re-renders all open margins. |
| `Alt` (combined with click) | Force theme refresh (see §1.2). |

**Implementation:**

- Subscribe to `KeyDown` on the path `TextBox`. Match `e.Key == Key.T` (case-insensitive — handle both `Key.T` and `e.SystemKey == Key.T` when Alt is held).
- The toggle flips `Options.SeparatorStyle` between `Backslash` and `ForwardSlash`, persists via `OptionsPage.SaveSettingsToStorage()`, and raises a `SeparatorChanged` event consumed by all live `FilePathMargin` instances.

No global VS command-table hotkeys are registered (the keystrokes are local to the focused margin only — this avoids conflicts with VS keybindings).

### 1.4 Path Parsing & Configurations

The displayed path is derived from `ITextBuffer` → `ITextDocument` → `FilePath` when available. The rendered string is a transformed version of that absolute path according to the following Options:

| Option | Type | Default | Description |
|---|---|---|---|
| `PathDisplayFormat` | enum `PathFormat` | `FullPath` | `FullPath`, `FileNameOnly`, `FileNameWithExtension`, `RelativeFromSolution`, `TrailingFolders` |
| `TrailingFolderLevels` | int | `0` | When `PathFormat == TrailingFolders`, show the last N path segments (file + N folders). Range 1–10. |
| `SeparatorStyle` | enum `Separator` | `Backslash` | `Backslash` or `ForwardSlash` — applied after all other transforms |
| `UppercaseDriveLetter` | bool | `true` | Force `c:\` → `C:\` |
| `ShowExtension` | bool | `true` | Strip extension when `false` |
| `TruncateLongPaths` | bool | `false` | When enabled, middle-truncate paths longer than `MaxPathLength` with `…` |
| `MaxPathLength` | int | `120` | Maximum characters before middle-truncation |
| `ShowPlaceholderForVirtualDocs` | bool | `true` | Display placeholder text for unsaved/virtual documents |
| `VirtualDocPlaceholder` | string | `"(no file)"` | Placeholder string |
| `MarginPlacement` | enum `MarginSlot` | `Bottom` | `Top`, `Bottom`, `BottomControl` |
| `MarginAlignment` | enum `HorizontalAlignment` | `Left` (`BottomControl` forces `Right`) | `Left`, `Center`, `Right` |
| `ShowInternalGeneratedPaths` | bool | `false` | Display path for internal/generated documents (see §1.6) |
| `InternalPathPrefixes` | string (newline-separated) | see §1.6 | Custom prefixes to treat as internal |
| `FontSizeScale` | double | `1.0` | Multiplier on the Environment Font size |
| `ShowTooltipOnTruncate` | bool | `true` | Show full path in tooltip when truncated |

### 1.5 Theme & Font Resilience

**Themes supported (must render correctly without manual color config):**

Blue, Dark, Light, Tan, Green, Purple, Red, Solarized (Dark), Solarized (Light), Dark-with-Light-editor, Light-with-Dark-editor, and all **High Contrast** modes (Windows HC1/HC2/HCBlack/HCWhite).

**Font:**

- The margin MUST inherit the user's **Environment Font** (Tools → Options → Environment → Fonts and Colors → Environment Font). This is obtained via `IEditorFormatMap` for the `Environment Font` map key, or via `VsFonts`/`EnvironmentalFont.CompositeFontFamily`.
- Font size is read from the same map; `FontSizeScale` (Options) is applied as a multiplier.
- When the Environment Font changes, the margin MUST re-render without a VS restart. Subscribe to `IEditorFormatMap.FormatMappingChanged`.
- Margin height auto-fits: `Height = fontLineHeight * FontSizeScale + verticalPadding(2px)`.

**Color Resolution:**

- Foreground = `EnvironmentColor.WindowTextColor` (via `IVsUIShell5` / `Microsoft.VisualStudio.PlatformUI.ThemeColorKey`).
- Background = `EnvironmentColor.WindowColor`.
- In High Contrast mode, fall back to `SystemColors.WindowTextColor` / `SystemColors.WindowColor` (never hard-code RGB).
- Border (top edge for Bottom slot, bottom edge for Top slot): 1px `EnvironmentColor.ControlDarkColor`.

**Theme Refresh Trigger (`Alt + Click`):**

- Re-queries all color tokens, re-applies brushes, and re-measures the margin height. Useful when a user changes the VS theme without restarting and the margin lags.

### 1.6 Edge Cases & Exception Exclusions

The reference extension documents specific crash scenarios that MUST be handled. The replacement MUST reproduce or exceed these fixes.

| Scenario | Required Behavior |
|---|---|
| GitHub Copilot `Temp.txt` | When `ShowInternalGeneratedPaths == false`, suppress display for paths matching `%TEMP%\Copilot*\Temp.txt` or containing the Copilot temp marker. Display placeholder instead. |
| SQL Database Compare (Schema/Data Compare) | The compare tool surfaces internal text buffers with no `ITextDocument`. The provider MUST short-circuit (return `null`/empty margin) when `ITextDocument` cannot be resolved AND `ShowInternalGeneratedPaths == false`. Prevents the documented "crash on second compare" bug. |
| Quick Watch / Conditional Breakpoint windows | These are `PredefinedTextViewRoles.EmdeddedPeek` / `Debugging` text views, NOT `Document` role. The provider's `[TextViewRole(PredefinedTextViewRoles.Document)]` filter excludes them automatically. No additional code needed, but verify the role filter is present. |
| `.less` Web Essentials preview pane | Same role-filter exclusion. |
| Directory Opus file-open warning | When opening a file via Directory Opus, the path may arrive in short (8.3) form. Normalize via `Path.GetFullPath` before display. |
| `.sql` files in SSMS | Must resolve correctly under SSMS 21/22 (which is a VS 2022 shell variant). |
| Underscore `_` in filename | Historical bug (v1.4.1) — ensure no regex/char-stripping strips underscores. |
| Conditional Breakpoint / Quick Watch font | Excluded by role filter; do not inject margins into these windows. |
| Web Essentials `.LESS` preview | Excluded by role filter. |
| Rapid tab switching | See §2.5 — all path resolution MUST be async and cancellation-safe. |

**Internal/Generated Document Detection:**

A document is considered "internal/generated" if ANY of the following hold:
1. `ITextDocument` is `null` for the buffer.
2. The `FilePath` starts with any prefix listed in `InternalPathPrefixes`.
3. The `FilePath` is under `%TEMP%` AND matches `*Copilot*` OR `*Temp*.txt`.
4. The `ITextBuffer.Properties` contains a `VSConstants.VsTextBuffer` with `IVsUserData` reporting a `VSUSERDATA` marker indicating generated content.

Default `InternalPathPrefixes`:
```
%TEMP%\Copilot
%TEMP%\Temp.txt
%TEMP%\VSGeneratedText
```
(Prefixes support `%ENVVAR%` expansion at resolution time.)

---

## 2. Technical Architecture & API Mapping

### 2.1 Editor Viewport Lifecycle Hooks

The extension hooks the text editor viewport via the MEF (Managed Extensibility Framework) composition model.

**Lifecycle entry point:**

```csharp
[Export(typeof(IWpfTextViewCreationListener))]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class TextViewCreationListener : IWpfTextViewCreationListener
{
    [Import] internal ITextDocumentFactoryService TextDocumentFactory { get; set; }
    [Import] internal IEditorFormatMapService EditorFormatMapService { get; set; }

    public void TextViewCreated(IWpfTextView textView)
    {
        // 1. Resolve ITextDocument from textView.TextDataModel.DocumentBuffer.
        // 2. Wire textView.GotAggregateFocus / LostAggregateFocus to refresh the margin.
        // 3. Wire ITextDocument.FilePathChanged.
        // 4. Attach the FilePathMargin to the active slot (Top/Bottom/BottomControl).
    }
}
```

**Notes:**
- `[ContentType("text")]` ensures the listener fires for all text-based content (code, markup, sql, proj files).
- `[TextViewRole(PredefinedTextViewRoles.Document)]` is CRITICAL — it excludes Quick Watch, Peek Definition, Embedded peek, and other auxiliary views that caused historical crashes.
- `IWpfTextViewCreationListener.TextViewCreated` is the ONLY safe place to attach. Do not use `IVsTextViewCreationListener` (it fires too early and lacks WPF access).

### 2.2 Margin Container & Layout Injection

The margin control is registered via `IWpfTextViewMarginProvider`:

```csharp
[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathMargin")]
[Order(After = PredefinedMarginNames.HorizontalScrollBar)]   // for Bottom slot
[Order(Before = PredefinedMarginNames.Top)]                   // for Top slot (separate provider class)
[MarginContainer(PredefinedMarginNames.Bottom)]               // or .Top, or .BottomControl
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathBottomMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin CreateMargin(IWpfTextViewHost wpfTextViewHost, IWpfTextViewMargin marginContainer)
        => new FilePathMargin(wpfTextViewHost, MarginSlot.Bottom);
}
```

Three provider classes are required (one per slot); only the one matching the current `Options.MarginPlacement` returns a non-null margin:

```csharp
public IWpfTextViewMargin CreateMargin(...)
    => Options.MarginPlacement == MarginSlot.Bottom
        ? new FilePathMargin(host, MarginSlot.Bottom)
        : null;
```

**BottomControl (Near Zoom) variant:**

```csharp
[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathZoomMargin")]
[Order(Before = PredefinedMarginNames.ZoomControl)]
[MarginContainer(PredefinedMarginNames.BottomControl)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathZoomMarginProvider : IWpfTextViewMarginProvider { ... }
```

### 2.3 Persistence Layer (DialogPage)

All user configuration persists via a `DialogPage` subclass exposed under **Tools → Options → File Path in Status Bar**.

```csharp
[ProvideOptionPage(typeof(OptionsPage),
    "File Path in Status Bar",   // category
    "General",                    // subcategory
    0,                            // resourceID (0 = use string attributes)
    0,                            // pageID
    true,                         // supportsAutomation
    new string[0])]               // keywords
internal sealed partial class OptionsPage : DialogPage
{
    // Properties decorated with [Category], [DisplayName], [Description]
    // override SaveSettingsToStorage / LoadSettingsFromStorage for custom serialization
}
```

**Registration (Package class):**

```csharp
[ProvideOptionPage(typeof(OptionsPage), "File Path in Status Bar", "General", 0, 0, true)]
[ProvideOptionPage(typeof(FormattingOptionsPage), "File Path in Status Bar", "Formatting", 0, 0, true)]
[ProvideOptionPage(typeof(AdvancedOptionsPage), "File Path in Status Bar", "Advanced", 0, 0, true)]
internal sealed class FilePathInStatusBarPackage : AsyncPackage { ... }
```

Three sub-pages (General / Formatting / Advanced) organize the configuration surface for usability parity with the reference extension.

### 2.4 Theme & Font Resolution Pipeline

A dedicated service resolves colors and fonts so the margin control stays dumb.

```csharp
internal interface IThemeResolutionService
{
    ThemeColors CurrentColors { get; }
    FontFamily EnvironmentFontFamily { get; }
    double EnvironmentFontSize { get; }
    event EventHandler ColorsChanged;
    Task RefreshAsync(CancellationToken ct);
}

internal sealed record ThemeColors(Color Foreground, Color Background, Color Border);
```

**Implementation:**
- Uses `IEditorFormatMapService.GetEditorFormatMap("text")` to read keys including `Environment Font`.
- Subscribes to `IEditorFormatMap.FormatMappingChanged` to re-fire `ColorsChanged`.
- Falls back to `SystemColors` when `Util.IsHighContrast` returns `true`.
- Caches brushes keyed by theme identity to avoid per-render allocation.

### 2.5 Thread-Safety & Concurrency Model

- All `ITextDocument`/`ITextBuffer` property reads MUST happen on the UI thread (joinable task context).
- Path resolution that may block (e.g., `Path.GetFullPath`, env var expansion) runs on `TaskPool` via `JoinableTaskFactory.RunAsync`, then marshals back to UI thread for rendering.
- The margin's `Dispose` cancels any in-flight path resolution `CancellationTokenSource` to prevent stale callbacks during rapid tab switches.
- A `ConcurrentDictionary<ITextView, FilePathMargin>` tracks live margins so the Options-changed event can fan-out refreshes without locks on the hot path.

---

## 3. Configuration Surface (Tools → Options → File Path in Status Bar)

### Page: General
- `MarginPlacement` (enum `MarginSlot`)
- `MarginAlignment` (enum `HorizontalAlignment`)
- `SeparatorStyle` (enum `Separator`)
- `ShowTooltipOnTruncate` (bool)

### Page: Formatting
- `PathDisplayFormat` (enum `PathFormat`)
- `TrailingFolderLevels` (int, 1–10)
- `UppercaseDriveLetter` (bool)
- `ShowExtension` (bool)
- `TruncateLongPaths` (bool)
- `MaxPathLength` (int, 10–500)
- `FontSizeScale` (double, 0.5–3.0)

### Page: Advanced
- `ShowInternalGeneratedPaths` (bool)
- `InternalPathPrefixes` (string, multiline)
- `ShowPlaceholderForVirtualDocs` (bool)
- `VirtualDocPlaceholder` (string)
- `EnableDiagnosticLogging` (bool) — writes to `%TEMP%\file-path-in-status-bar.log`

---

## 4. Non-Functional Requirements

| Attribute | Target |
|---|---|
| Cold-load latency | < 50ms added to text view open (must not block typing) |
| Memory per margin | < 50 KB resident |
| CPU idle footprint | 0% (event-driven; no polling timers) |
| Compatibility | VS 2017 (15.x), 2019 (16.x), 2022 (17.x), 2026 (18.x), SSMS 21/22 |
| Target framework per VS version | `net462` (VS 2017/2019), `net472` (VS 2022/SSMS 21), `net8.0-windows` (VS 2026/SSMS 22) |
| Async package init | Required (`AsyncPackage`) — never block UI thread on `InitializeAsync` |
| Telemetry | None (no AppInsights, no remote calls) |
| Crash tolerance | All exceptions in margin code caught; never propagates to crash the host |

---

# PART 2 — STEP-BY-STEP IMPLEMENTATION PLAN FOR CODING LLMs

> Each phase below is normative. Code-generation LLMs MUST produce files at the stated paths with the stated signatures. Inline `// LLM:` markers call out non-obvious requirements.

---

## Phase 1: Multi-Target VSIX Setup & Manifest

### 1.1 Solution Layout

```
file-path-in-status-bar.sln
└── src/
    └── FilePathInStatusBar/
        ├── FilePathInStatusBar.csproj        (multi-targeted SDK-style project)
        ├── source.extension.vsixmanifest      (manifest, see Appendix B)
        ├── Assets/
        │   ├── icon.png                       (100x100, PNG)
        │   ├── license.rtf
        │   └── preview.png
        ├── Packages/
        │   └── FilePathInStatusBarPackage.cs
        ├── Options/
        │   ├── OptionsPage.cs
        │   ├── FormattingOptionsPage.cs
        │   ├── AdvancedOptionsPage.cs
        │   ├── Enums.cs
        │   └── OptionsService.cs
        ├── Margins/
        │   ├── FilePathMargin.xaml
        │   ├── FilePathMargin.xaml.cs
        │   ├── FilePathBottomMarginProvider.cs
        │   ├── FilePathTopMarginProvider.cs
        │   ├── FilePathZoomMarginProvider.cs
        │   └── TextViewCreationListener.cs
        ├── Theming/
        │   ├── IThemeResolutionService.cs
        │   ├── ThemeResolutionService.cs
        │   └── ThemeColors.cs
        ├── Paths/
        │   ├── PathFormatter.cs
        │   ├── InternalPathDetector.cs
        │   └── ClipboardHelper.cs
        └── Logging/
            └── Logger.cs
```

### 1.2 csproj (multi-target)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net462;net472;net8.0-windows</TargetFrameworks>
    <LangVersion>latest</LangVersion>
    <UseWPF>true</UseWPF>
    <GeneratePkgDefFile>true</GeneratePkgDefFile>
    <IncludeAssemblyInVSIXContainer>true</IncludeAssemblyInVSIXContainer>
    <IncludeDebugSymbolsInVSIXContainer>false</IncludeDebugSymbolsInVSIXContainer>
    <CopyBuildOutputToOutputDirectory>true</CopyBuildOutputToOutputDirectory>
    <CopyOutputSymbolsToOutputDirectory>false</CopyOutputSymbolsToOutputDirectory>
    <VSSDK_TARGET_PLATFORM_VERSION Condition="'$(TargetFramework)' == 'net462'">10.0</VSSDK_TARGET_PLATFORM_VERSION>
    <VSSDK_TARGET_PLATFORM_VERSION Condition="'$(TargetFramework)' == 'net472'">11.0</VSSDK_TARGET_PLATFORM_VERSION>
    <VSSDK_TARGET_PLATFORM_VERSION Condition="'$(TargetFramework)' == 'net8.0-windows'">17.0</VSSDK_TARGET_PLATFORM_VERSION>
  </PropertyGroup>
  <ItemGroup Condition="'$(TargetFramework)' == 'net462'">
    <PackageReference Include="Microsoft.VisualStudio.SDK" Version="15.0.26606" />
  </ItemGroup>
  <ItemGroup Condition="'$(TargetFramework)' == 'net472'">
    <PackageReference Include="Microsoft.VisualStudio.SDK" Version="17.0.31902" />
  </ItemGroup>
  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0-windows'">
    <PackageReference Include="Microsoft.VisualStudio.SDK" Version="17.10.40000" />
    <PackageReference Include="Microsoft.VisualStudio.Threading" Version="17.10.40" />
  </ItemGroup>
</Project>
```

### 1.3 VSIX Manifest (`source.extension.vsixmanifest`)

See **Appendix B** for the full template. Key elements:

```xml
<PackageManifest Version="2.0.0" xmlns="http://schemas.microsoft.com/developer/vsx-schema/2011" xmlns:d="http://schemas.microsoft.com/developer/vsx-schema-design/2011">
  <Metadata>
    <Identity Id="file-path-in-status-bar....GUID..." Version="1.0.0" Language="en-US" Publisher="OpenSource" />
    <DisplayName>File Path in Status Bar</DisplayName>
    <Description xml:space="preserve">Displays the full path of the current file at the top, bottom, or near the zoom control of the Visual Studio editor.</Description>
    <Tags>editor, margin, file path, status bar</Tags>
    <GalleryFlags>Public</GalleryFlags>
  </Metadata>
  <Installation>
    <InstallationTarget Id="Microsoft.VisualStudio.Community" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.Pro" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.Enterprise" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.IntegratedShell" Version="[15.0,19.0)" />
  </Installation>
  <Dependencies>
    <Dependency Id="Microsoft.Framework.NDP" DisplayName=".NET Framework" d:Source="Manual" Version="[4.6.2,)" />
  </Dependencies>
  <Assets>
    <Asset Type="Microsoft.VisualStudio.VsPackage" d:Source="Project" d:ProjectName="%CurrentProject%" Path="|$CurrentProject$|" />
  </Assets>
</PackageManifest>
```

**SSMS 21/22 Note:** SSMS 21+ is built on the VS 2022 shell; the `Microsoft.VisualStudio.IntegratedShell` target covers it. The extension VSIX must include `ssms` in its `InstallationTarget` list if first-class SSMS detection is desired:

```xml
<InstallationTarget Id="Microsoft.VisualStudio.Community" Version="[15.0,19.0)" />
```

SSMS does not have its own installation target ID; it consumes the same shell. The reference extension's note that "SSMS was temporarily removed from the VSIX due to Marketplace configuration restrictions" is a publisher workaround — the replacement extension ships it enabled because we control the publishing flow.

### 1.4 AsyncPackage Registration

```csharp
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideOptionPage(typeof(OptionsPage), "File Path in Status Bar", "General", 0, 0, true)]
[ProvideOptionPage(typeof(FormattingOptionsPage), "File Path in Status Bar", "Formatting", 0, 0, true)]
[ProvideOptionPage(typeof(AdvancedOptionsPage), "File Path in Status Bar", "Advanced", 0, 0, true)]
[Guid("XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX")]  // LLM: generate a stable GUID
internal sealed class FilePathInStatusBarPackage : AsyncPackage
{
    protected override async Task InitializeAsync(CancellationToken ct, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(ct);
        // Initialize OptionsService (loads persisted settings).
        // Register IThemeResolutionService MEF export.
        // Subscribe to EnvDTE.DTE.Events.SolutionEvents for relative-path resolution context.
    }
}
```

---

## Phase 2: Configuration Mapping (`OptionsPage.cs`)

### 2.1 Enums (`Options/Enums.cs`)

```csharp
namespace FilePathInStatusBar.Options;

public enum MarginSlot { Top, Bottom, BottomControl }
public enum Separator { Backslash, ForwardSlash }
public enum PathFormat { FullPath, FileNameOnly, FileNameWithExtension, RelativeFromSolution, TrailingFolders }
```

### 2.2 `OptionsPage.cs` (General page)

```csharp
using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace FilePathInStatusBar.Options;

internal sealed partial class OptionsPage : DialogPage
{
    private MarginSlot _placement = MarginSlot.Bottom;
    [Category("Layout")]
    [DisplayName("Margin placement")]
    [Description("Where to render the file path: Top, Bottom, or Near Zoom Control.")]
    public MarginSlot MarginPlacement
    {
        get => _placement;
        set => SetProperty(ref _placement, value);
    }

    private System.Windows.HorizontalAlignment _alignment = System.Windows.HorizontalAlignment.Left;
    [Category("Layout")]
    [DisplayName("Alignment")]
    [Description("Horizontal alignment of the path text (forced Right when placement = Near Zoom Control).")]
    public System.Windows.HorizontalAlignment MarginAlignment
    {
        get => _alignment;
        set => SetProperty(ref _alignment, value);
    }

    private Separator _separator = Separator.Backslash;
    [Category("Display")]
    [DisplayName("Separator character")]
    [Description("Directory separator: Backslash (\\) or Forward Slash (/). Press T while focused on the path to toggle.")]
    public Separator SeparatorStyle
    {
        get => _separator;
        set => SetProperty(ref _separator, value);
    }

    private bool _showTooltip = true;
    [Category("Display")]
    [DisplayName("Show tooltip when truncated")]
    [Description("When the path is truncated, display the full path as a tooltip.")]
    public bool ShowTooltipOnTruncate
    {
        get => _showTooltip;
        set => SetProperty(ref _showTooltip, value);
    }
}
```

### 2.3 `FormattingOptionsPage.cs` and `AdvancedOptionsPage.cs`

Mirror the structure above. Each property decorated with `[Category]`, `[DisplayName]`, `[Description]`. Defaults per §1.4 table.

### 2.4 `OptionsService.cs` (singleton accessor)

```csharp
internal static class OptionsService
{
    public static event EventHandler? Changed;
    public static event EventHandler? SeparatorChanged;

    private static OptionsPage? _general;
    private static FormattingOptionsPage? _formatting;
    private static AdvancedOptionsPage? _advanced;

    public static void Initialize(OptionsPage g, FormattingOptionsPage f, AdvancedOptionsPage a)
    {
        _general = g; _formatting = f; _advanced = a;
        _general.Saved += (s, e) => RaiseChanged();
        _formatting.Saved += (s, e) => RaiseChanged();
        _advanced.Saved += (s, e) => RaiseChanged();
    }

    public static OptionsPage General => _general!;
    public static FormattingOptionsPage Formatting => _formatting!;
    public static AdvancedOptionsPage Advanced => _advanced!;

    public static void ToggleSeparator()
    {
        General.SeparatorStyle = General.SeparatorStyle == Separator.Backslash
            ? Separator.ForwardSlash
            : Separator.Backslash;
        General.SaveSettingsToStorage();
        SeparatorChanged?.Invoke(null, EventArgs.Empty);
    }

    private static void RaiseChanged() => Changed?.Invoke(null, EventArgs.Empty);
}
```

---

## Phase 3: The Interactive WPF Margin Control

### 3.1 `FilePathMargin.xaml`

```xml
<UserControl x:Class="FilePathInStatusBar.Margins.FilePathMargin"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Background="Transparent"
             Focusable="True">
    <UserControl.Resources>
        <Style x:Key="PathTextStyle" TargetType="TextBox">
            <Setter Property="IsReadOnly" Value="True" />
            <Setter Property="IsReadOnlyCaretVisible" Value="True" />
            <Setter Property="BorderThickness" Value="0" />
            <Setter Property="Background" Value="Transparent" />
            <Setter Property="Cursor" Value="IBeam" />
            <Setter Property="HorizontalAlignment" Value="Stretch" />
            <Setter Property="VerticalAlignment" Value="Center" />
            <Setter Property="Margin" Value="6,0,6,0" />
            <Setter Property="TextWrapping" Value="NoWrap" />
            <Setter Property="TextTrimming" Value="CharacterEllipsis" />
        </Style>
    </UserControl.Resources>
    <Border x:Name="RootBorder" Padding="0">
        <Grid>
            <TextBox x:Name="PathTextBox"
                     Style="{StaticResource PathTextStyle}"
                     KeyDown="PathTextBox_KeyDown"
                     PreviewMouseRightButtonDown="PathTextBox_PreviewMouseRightButtonDown"
                     PreviewMouseLeftButtonDown="PathTextBox_PreviewMouseLeftButtonDown"
                     MouseDoubleClick="PathTextBox_MouseDoubleClick" />
        </Grid>
    </Border>
</UserControl>
```

### 3.2 `FilePathMargin.xaml.cs` (signatures only — implement bodies)

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace FilePathInStatusBar.Margins;

public partial class FilePathMargin : UserControl, IWpfTextViewMargin
{
    private readonly IWpfTextViewHost _host;
    private readonly MarginSlot _slot;
    private readonly IThemeResolutionService _theme;
    private readonly CancellationTokenSource _cts = new();
    private DateTime _lastRightClick;

    public FilePathMargin(IWpfTextViewHost host, MarginSlot slot)
    {
        InitializeComponent();
        _host = host; _slot = slot;
        _theme = ThemeResolutionService.Instance;
        Loaded += OnLoaded;
        Unloaded += OnDisposed;
    }

    private void OnLoaded(object? s, RoutedEventArgs e)
    {
        ApplyTheme();
        RefreshPath();
        _theme.ColorsChanged += OnColorsChanged;
        OptionsService.Changed += OnOptionsChanged;
        OptionsService.SeparatorChanged += OnSeparatorChanged;
        _host.TextView.GotAggregateFocus += OnFocusChanged;
        _host.TextView.LostAggregateFocus += OnFocusChanged;
        if (_host.TextView.TextDataModel.DocumentBuffer.Properties.TryGetProperty<ITextDocument>(typeof(ITextDocument), out var doc))
            doc.FilePathChanged += OnFilePathChanged;
    }

    private void OnDisposed(object? s, RoutedEventArgs e) => Dispose();

    private void ApplyTheme()
    {
        // LLM: read _theme.CurrentColors; set RootBorder.Background, PathTextBox.Foreground, RootBorder.BorderBrush (top/bottom 1px)
    }

    private async void RefreshPath()
    {
        try
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(_cts.Token);
            var path = PathFormatter.Format(_host, OptionsService.General, OptionsService.Formatting, OptionsService.Advanced);
            // LLM: handle placeholder for null path
            Dispatcher.Invoke(() => PathTextBox.Text = path, _cts.Token);
        }
        catch (OperationCanceledException) { /* expected on tab switch */ }
        catch (Exception ex) { Logger.Log(ex); }
    }

    private void PathTextBox_KeyDown(object? s, KeyEventArgs e)
    {
        // LLM: match Key.T (case-insensitive); call OptionsService.ToggleSeparator().
        // Also intercept Alt (already triggers via MouseLeftButtonDown below).
    }

    private void PathTextBox_PreviewMouseLeftButtonDown(object? s, MouseButtonEventArgs e)
    {
        // LLM: if Alt is held -> _theme.RefreshAsync(); if Ctrl held -> OpenContainingFolder(); else let TextBox handle selection.
    }

    private void PathTextBox_PreviewMouseRightButtonDown(object? s, MouseButtonEventArgs e)
    {
        // LLM: detect double right-click via DateTime.Now - _lastRightClick < SystemInformation.DoubleClickTime.
        //   On double: OpenContainingFolder() and suppress default.
        //   On single: let PreviewMouseRightButtonUp perform Clipboard.SetText(path).
        _lastRightClick = DateTime.Now;
    }

    private void PathTextBox_MouseDoubleClick(object? s, MouseButtonEventArgs e) => OpenContainingFolder();

    private void OpenContainingFolder()
    {
        // LLM: Process.Start("explorer.exe", $"/select,\"{path}\"");  try/catch ExternalException.
    }

    // IWpfTextViewMargin
    public FrameworkElement VisualElement => this;
    public double MarginSize { get; private set; } // computed from Environment Font height
    public bool Enabled => true;
    public ITextViewMargin? GetTextViewMargin(string marginName) => marginName == "FilePathMargin" ? this : null;

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _theme.ColorsChanged -= OnColorsChanged;
        OptionsService.Changed -= OnOptionsChanged;
        OptionsService.SeparatorChanged -= OnSeparatorChanged;
        _host.TextView.GotAggregateFocus -= OnFocusChanged;
        _host.TextView.LostAggregateFocus -= OnFocusChanged;
    }
}
```

### 3.3 Event Semantics Summary

| Event | Required check | Action |
|---|---|---|
| `PreviewMouseLeftButtonDown` | `(Keyboard.Modifiers & ModifierKeys.Control) != 0` | `OpenContainingFolder()` |
| `PreviewMouseLeftButtonDown` | `(Keyboard.Modifiers & ModifierKeys.Alt) != 0` | `_theme.RefreshAsync()` (mark `e.Handled = true`) |
| `PreviewMouseLeftButtonDown` | else | Pass through (TextBox selection) |
| `PreviewMouseRightButtonDown` | Double-click window active | `OpenContainingFolder()` |
| `PreviewMouseRightButtonUp` | Single right-click | `Clipboard.SetText(path)` |
| `KeyDown` Key==`T` | Margin focused | `OptionsService.ToggleSeparator()` |

---

## Phase 4: Workspace Viewport Provider

### 4.1 `FilePathBottomMarginProvider.cs`

```csharp
using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using Microsoft.VisualStudio.Shell;
using FilePathInStatusBar.Options;

namespace FilePathInStatusBar.Margins;

[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathBottomMargin")]
[Order(After = PredefinedMarginNames.HorizontalScrollBar)]
[MarginContainer(PredefinedMarginNames.Bottom)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathBottomMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin CreateMargin(IWpfTextViewHost host, IWpfTextViewMargin container)
        => OptionsService.General.MarginPlacement == MarginSlot.Bottom
            ? new FilePathMargin(host, MarginSlot.Bottom)
            : null!;
}
```

### 4.2 `FilePathTopMarginProvider.cs`

```csharp
[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathTopMargin")]
[Order(Before = PredefinedMarginNames.Top)]
[MarginContainer(PredefinedMarginNames.Top)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathTopMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin CreateMargin(IWpfTextViewHost host, IWpfTextViewMargin container)
        => OptionsService.General.MarginPlacement == MarginSlot.Top
            ? new FilePathMargin(host, MarginSlot.Top)
            : null!;
}
```

### 4.3 `FilePathZoomMarginProvider.cs` (Near Zoom Control)

```csharp
[Export(typeof(IWpfTextViewMarginProvider))]
[Name("FilePathZoomMargin")]
[Order(Before = PredefinedMarginNames.ZoomControl)]
[MarginContainer(PredefinedMarginNames.BottomControl)]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class FilePathZoomMarginProvider : IWpfTextViewMarginProvider
{
    public IWpfTextViewMargin CreateMargin(IWpfTextViewHost host, IWpfTextViewMargin container)
        => OptionsService.General.MarginPlacement == MarginSlot.BottomControl
            ? new FilePathMargin(host, MarginSlot.BottomControl)
            : null!;
}
```

### 4.4 `TextViewCreationListener.cs`

```csharp
[Export(typeof(IWpfTextViewCreationListener))]
[ContentType("text")]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class TextViewCreationListener : IWpfTextViewCreationListener
{
    public void TextViewCreated(IWpfTextView textView)
    {
        // LLM: nothing to do here; the providers handle margin creation.
        // This listener exists to subscribe to focus/path-change events if needed
        // beyond what the margin itself wires (currently no-op for parity with reference).
    }
}
```

---

## Phase 5: Thread-Safe Exception Handling & Edge Cases

### 5.1 `PathFormatter.cs` (safe path resolution)

```csharp
internal static class PathFormatter
{
    public static string Format(IWpfTextViewHost host, OptionsPage g, FormattingOptionsPage f, AdvancedOptionsPage a)
    {
        if (!TryGetFilePath(host, out var rawPath))
            return a.ShowPlaceholderForVirtualDocs ? a.VirtualDocPlaceholder : string.Empty;

        if (!a.ShowInternalGeneratedPaths && InternalPathDetector.IsInternal(rawPath))
            return a.ShowPlaceholderForVirtualDocs ? a.VirtualDocPlaceholder : string.Empty;

        // LLM: normalize 8.3 via Path.GetFullPath (Directory Opus fix).
        try { rawPath = Path.GetFullPath(rawPath); }
        catch (Exception ex) { Logger.Log(ex); /* fall through with raw */ }

        var formatted = ApplyFormat(rawPath, f);
        formatted = ApplySeparator(formatted, g.SeparatorStyle);
        formatted = ApplyDriveCasing(formatted, f.UppercaseDriveLetter);
        if (!f.ShowExtension) formatted = StripExtension(formatted);
        if (f.TruncateLongPaths && formatted.Length > f.MaxPathLength)
            formatted = MiddleTruncate(formatted, f.MaxPathLength);
        return formatted;
    }

    private static bool TryGetFilePath(IWpfTextViewHost host, out string path)
    {
        path = string.Empty;
        try
        {
            if (host.TextView.TextDataModel.DocumentBuffer.Properties.TryGetProperty<ITextDocument>(typeof(ITextDocument), out var doc)
                && !string.IsNullOrWhiteSpace(doc?.FilePath))
            {
                path = doc.FilePath;
                return true;
            }
        }
        catch (Exception ex) { Logger.Log(ex); }
        return false;
    }

    // ApplyFormat, ApplySeparator, ApplyDriveCasing, StripExtension, MiddleTruncate — see §1.4 table.
}
```

### 5.2 `InternalPathDetector.cs`

```csharp
internal static class InternalPathDetector
{
    public static bool IsInternal(string path)
    {
        try
        {
            var expanded = Environment.ExpandEnvironmentVariables(path);
            var temp = Environment.ExpandEnvironmentVariables("%TEMP%");
            var prefixes = OptionsService.Advanced.InternalPathPrefixes
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(Environment.ExpandEnvironmentVariables);
            if (prefixes.Any(p => expanded.StartsWith(p, StringComparison.OrdinalIgnoreCase))) return true;
            if (expanded.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(expanded);
                if (name.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) >= 0
                    || expanded.IndexOf("Copilot", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
        }
        catch (Exception ex) { Logger.Log(ex); }
        return false;
    }
}
```

### 5.3 `ClipboardHelper.cs`

```csharp
internal static class ClipboardHelper
{
    public static void SetTextSafe(string text)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try { System.Windows.Clipboard.SetText(text); return; }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                Logger.Log(ex);
                Thread.Sleep(50);
            }
        }
    }
}
```

### 5.4 `Logger.cs`

```csharp
internal static class Logger
{
    private static readonly string _path = Path.Combine(
        Path.GetTempPath(), "file-path-in-status-bar.log");

    public static void Log(Exception ex)
    {
        if (!OptionsService.Advanced.EnableDiagnosticLogging) return;
        try
        {
            File.AppendAllText(_path,
                $"[{DateTime.Now:O}] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n");
        }
        catch { /* never throw from logger */ }
    }
}
```

### 5.5 Required try/catch boundaries (checklist)

| Location | Catch | Action |
|---|---|---|
| `RefreshPath` body | `OperationCanceledException` | swallow |
| `RefreshPath` body | `Exception` | `Logger.Log`, continue |
| `OpenContainingFolder` | `Win32Exception`, `ExternalException` | `Logger.Log` |
| `ClipboardHelper.SetTextSafe` | `ExternalException` | retry up to 5× |
| `CreateMargin` (each provider) | `Exception` | `Logger.Log`; return `null` (no margin) |
| `TryGetFilePath` | `Exception` | `Logger.Log`; return `false` |
| `Logger.Log` | `Exception` | swallow (never rethrow) |
| `ApplyTheme` | `Exception` | `Logger.Log`; fall back to `SystemColors` |

---

## Phase 6: Build, Pack & Publish

### 6.1 Build

```powershell
dotnet build src\FilePathInStatusBar\FilePathInStatusBar.csproj -c Release
```

Produces three `bin\Release\<TFM>\` outputs. The VSIX project packs them via the `VSSDK` build target into a single `.vsix`.

### 6.2 Test matrix

| Host | Version | TFM | Smoke test |
|---|---|---|---|
| VS 2017 | 15.9 | net462 | open C# file, verify path shows |
| VS 2019 | 16.11 | net462 | open .sql file |
| VS 2022 | 17.x | net472 | toggle separator, open containing folder |
| VS 2026 | 18.x | net8.0-windows | verify theme refresh on Alt+Click |
| SSMS 21 | (VS 2022 shell) | net472 | open .sql query |
| SSMS 22 | (VS 2026 shell) | net8.0-windows | open .sql query, run Schema Compare twice |

### 6.3 Publish

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\Enterprise\VSSDK\vsixpub.exe" `
    /create "%SRC%\bin\Release\VSIX\file-path-in-status-bar.vsix" `
    /output "publish"
```

Or via `VsixPublisher` CLI with `publishManifest.json`.

---

# APPENDICES

## Appendix A — Namespace & File Map

| Namespace | Purpose |
|---|---|
| `FilePathInStatusBar` | Root |
| `FilePathInStatusBar.Packages` | `AsyncPackage` |
| `FilePathInStatusBar.Options` | `DialogPage`s + enums + `OptionsService` |
| `FilePathInStatusBar.Margins` | Margin control + providers + listener |
| `FilePathInStatusBar.Theming` | Theme/font resolution |
| `FilePathInStatusBar.Paths` | Path formatting + clipboard + detection |
| `FilePathInStatusBar.Logging` | Logger |

## Appendix B — Full VSIX Manifest Template

```xml
<?xml version="1.0" encoding="utf-8"?>
<PackageManifest Version="2.0.0" xmlns="http://schemas.microsoft.com/developer/vsx-schema/2011" xmlns:d="http://schemas.microsoft.com/developer/vsx-schema-design/2011">
  <Metadata>
    <Identity Language="en-US" Id="file-path-in-status-bar" Version="1.0.0" Publisher="OpenSource" />
    <DisplayName>File Path in Status Bar</DisplayName>
    <Description xml:space="preserve">Displays the full path of the current file at the top, bottom, or near the zoom control of the Visual Studio editor. Free, open-source replacement for FilePathOnFooter.</Description>
    <MoreInfo>https://github.com/yourorg/file-path-in-status-bar</MoreInfo>
    <License>license.rtf</License>
    <Icon>icon.png</Icon>
    <PreviewImage>preview.png</PreviewImage>
    <Tags>editor, margin, file path, status bar, footer, open source</Tags>
    <GalleryFlags>Public</GalleryFlags>
    <Properties>
      <Property Id="Microsoft.VisualStudio.CodeSense" Value="false" />
      <Property Id="Microsoft.VisualStudio.ExtensionSupports" Value="VisualStudio,SSMS" />
    </Properties>
  </Metadata>
  <Installation InstalledByMsi="false">
    <InstallationTarget Id="Microsoft.VisualStudio.Community" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.Pro" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.Enterprise" Version="[15.0,19.0)" />
    <InstallationTarget Id="Microsoft.VisualStudio.IntegratedShell" Version="[15.0,19.0)" />
  </Installation>
  <Dependencies>
    <Dependency Id="Microsoft.Framework.NDP" DisplayName=".NET Framework" d:Source="Manual" Version="[4.6.2,)" />
  </Dependencies>
  <Assets>
    <Asset Type="Microsoft.VisualStudio.VsPackage" d:Source="Project" d:ProjectName="%CurrentProject%" Path="|%CurrentProject%|" />
  </Assets>
</PackageManifest>
```

## Appendix C — AsyncPackage Registration Snippets

```csharp
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideAutoLoad(UIContextGuids.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideAutoLoad(UIContextGuids.SolutionExists, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideOptionPage(typeof(OptionsPage), "File Path in Status Bar", "General", 0, 0, true)]
[ProvideOptionPage(typeof(FormattingOptionsPage), "File Path in Status Bar", "Formatting", 0, 0, true)]
[ProvideOptionPage(typeof(AdvancedOptionsPage), "File Path in Status Bar", "Advanced", 0, 0, true)]
[Guid("F9B7D2A1-4C3E-4A6B-9D1F-2E8C5A7B3D09")]
internal sealed class FilePathInStatusBarPackage : AsyncPackage
{
    protected override async Task InitializeAsync(CancellationToken ct, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(ct);
        var general = (OptionsPage)GetDialogPage(typeof(OptionsPage));
        var formatting = (FormattingOptionsPage)GetDialogPage(typeof(FormattingOptionsPage));
        var advanced = (AdvancedOptionsPage)GetDialogPage(typeof(AdvancedOptionsPage));
        OptionsService.Initialize(general, formatting, advanced);
        await ThemeResolutionService.InitializeAsync(this);
    }
}
```

## Appendix D — Theme Color Token Reference

| Purpose | Token / Key | Fallback (HC) |
|---|---|---|
| Foreground text | `EnvironmentColor.WindowTextColor` (`VsColors.WindowText`) | `SystemColors.WindowTextColor` |
| Background | `EnvironmentColor.WindowColor` (`VsColors.Window`) | `SystemColors.WindowColor` |
| Border (1px) | `EnvironmentColor.ControlDarkColor` (`VsColors.ControlDark`) | `SystemColors.ControlDarkColor` |
| Environment Font family | `IEditorFormatMap["Environment Font"].DictionaryProperties["FontFamily"]` | `SystemFonts.MessageFontFamily` |
| Environment Font size | `IEditorFormatMap["Environment Font"].DictionaryProperties["FontSize"]` | `SystemFonts.MessageFontSize` |

## Appendix E — Glossary

- **MEF** — Managed Extensibility Framework. VS uses `[Export]`/`[Import]` for editor extension composition.
- **Margin** — A WPF element injected into the text view's margin container (top/bottom/zoom).
- **DialogPage** — VS persistence primitive for Tools → Options pages.
- **AsyncPackage** — Modern async-initialized VS package.
- **ITextDocument** — Buffer-level abstraction carrying a `FilePath`; absent for virtual/generated buffers.
- **PredefinedTextViewRoles.Document** — Role filter excluding Quick Watch, Peek, and auxiliary views.
- **JoinableTaskFactory** — VS threading primitive allowing await to marshal back to the UI thread safely.

---

**END OF DOCUMENT**

> *This file is the single source of truth. Any divergence discovered during implementation MUST be reflected back here before code is merged.*
