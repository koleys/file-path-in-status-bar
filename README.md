# File Path in Status Bar

A **100% free, open-source** Visual Studio extension that displays the full file path of the currently active document at the top, bottom, or near the zoom control of the editor.

> Free forever. No trial periods. No paywalls. No licensing restrictions.

---

## Features

| Feature | Description |
|---------|-------------|
| **Three placement modes** | Top, Bottom, or Near Zoom Control |
| **Open containing folder** | Ctrl+Click or Double Right-Click to open in File Explorer |
| **Copy full path** | Single Right-Click copies the full path to clipboard |
| **Text selection** | Drag-select to copy partial paths |
| **Toggle separator** | Press `T` while focused to switch between `\` and `/` |
| **Force theme refresh** | Alt+Click to re-read VS theme colors |
| **Path formatting** | Full path, filename only, filename with extension, trailing folders |
| **Truncation** | Middle-truncate long paths with configurable max length |
| **Theme support** | Blue, Dark, Light, Tan, Green, Purple, Red, Solarized, High Contrast |
| **Environment font** | Inherits font from Tools > Options > Environment > Fonts and Colors |
| **Virtual document handling** | Configurable placeholder for unsaved/virtual documents |
| **Internal file exclusion** | Hides Copilot temp files and generated documents |

## Supported IDEs

| IDE | Version |
|-----|---------|
| Visual Studio | 2017 (15.x), 2019 (16.x), 2022 (17.x) |
| SQL Server Management Studio | 21, 22 |

## Installation

### From Source

```bash
git clone https://github.com/your-org/file-path-in-status-bar.git
cd file-path-in-status-bar
```

**Building the core library (CLI):**

```bash
dotnet build src\FilePathInStatusBar.Core\FilePathInStatusBar.Core.csproj -c Release
```

**Building the VSIX (requires Visual Studio):**

Open `file-path-in-status-bar.sln` in Visual Studio 2022, select `FilePathInStatusBar.Vsix` as the startup project, and build. The `.vsix` file will be generated in the output directory.

**Running tests:**

```bash
dotnet test tests\FilePathInStatusBar.Tests\FilePathInStatusBar.Tests.csproj --collect:"XPlat Code Coverage"
```

### Install the VSIX

After building, double-click the generated `.vsix` file to install into Visual Studio.

## Configuration

Navigate to **Tools > Options > File Path in Status Bar** to configure:

### General
- **Margin placement** - Top, Bottom, or Near Zoom Control
- **Separator character** - Backslash (`\`) or Forward Slash (`/`)
- **Show tooltip when truncated** - Full path tooltip on hover

### Formatting
- **Path display format** - Full path, filename only, filename with extension, trailing folders
- **Trailing folder levels** - Number of path segments (1-10)
- **Uppercase drive letter** - Force `c:` to `C:`
- **Show file extension** - Toggle extension visibility
- **Truncate long paths** - Middle-truncate with ellipsis
- **Maximum path length** - Characters before truncation (10-500)
- **Font size scale** - Multiplier on Environment Font (0.5-3.0)

### Advanced
- **Show internal/generated paths** - Display paths for Copilot and generated files
- **Show placeholder for virtual docs** - Enable placeholder text
- **Virtual document placeholder** - Custom placeholder string
- **Enable diagnostic logging** - Write logs to `%TEMP%\FilePathInStatusBar.log`

## Click Behaviors

| Action | Result |
|--------|--------|
| Ctrl + Left Click | Open containing folder in File Explorer |
| Double Right Click | Open containing folder in File Explorer |
| Single Right Click | Copy full file path to clipboard |
| Left Click + Drag | Select text for partial path copy |
| Alt + Click | Force theme refresh |
| Press `T` (while focused) | Toggle `\` / `/` separator |

## Theme Compatibility

All Visual Studio themes are supported:

- Blue, Dark, Light, Tan, Green, Purple, Red
- Solarized (Dark), Solarized (Light)
- Dark with Light Editor, Light with Dark Editor
- High Contrast (all variants)

## Project Structure

```
file-path-in-status-bar/
├── src/
│   ├── FilePathInStatusBar.Core/       Core library (multi-targeted)
│   │   ├── Options/                     Option models and service
│   │   ├── Paths/                       Path formatting and detection
│   │   ├── Theming/                     Theme resolution abstractions
│   │   ├── Clipboard/                   Clipboard helpers
│   │   └── Logging/                     Diagnostic logging
│   └── FilePathInStatusBar.Vsix/       VSIX extension
│       ├── Margins/                     WPF margin control and providers
│       ├── Options/                     VS DialogPage implementations
│       └── Properties/                  Assembly info
├── tests/
│   ├── FilePathInStatusBar.Tests/      Unit tests (xUnit + coverlet)
│   └── CoverageReport/                  Coverage output
├── Docs/
│   └── architecture_and_spec.md        Technical blueprint
├── file-path-in-status-bar.sln         Solution file
├── Directory.Build.props               Shared build settings
└── .editorconfig                       Code style rules
```

## Architecture

The extension uses the Visual Studio MEF (Managed Extensibility Framework) composition model:

1. **`IWpfTextViewCreationListener`** - Fires when a text editor opens
2. **`IWpfTextViewMarginProvider`** - Creates the margin control at the configured slot
3. **`IWpfTextViewMargin`** - The WPF `UserControl` rendering the file path
4. **`AsyncPackage`** - Loads settings from `Tools > Options` DialogPages

All configuration is managed through a singleton `OptionsService` that notifies margin instances of changes via events.

## Tech Stack

- **Language**: C# 12
- **Frameworks**: .NET Framework 4.6.2, 4.7.2, .NET 8.0 (Windows)
- **UI**: WPF (Windows Presentation Foundation)
- **Testing**: xUnit 2.9, coverlet.collector 6.0
- **Build**: MSBuild / Visual Studio 2022+

## License

[MIT License](LICENSE) - Free for personal and commercial use.
