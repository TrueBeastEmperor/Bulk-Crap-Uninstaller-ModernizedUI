# Bulk Crap Uninstaller · Modern UI

**[Download BCUninstaller Modern UI 6.3.0 revision 2 for Windows x64 (.exe, 68 MiB)](https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI/releases/download/v6.3.0-modern.2/BCUninstaller-ModernUI-6.3.0-Modern2-Setup.exe)**

Requires Windows 10 or 11 on an x64 PC. Setup installs Modern UI in a separate folder and includes the .NET 8 Desktop Runtime. The installer is unsigned. Close any running copy before installing. [Release notes and SHA-256 checksum](https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI/releases/tag/v6.3.0-modern.2)

A Windows desktop fork of [BCUninstaller 6.3](https://github.com/BCUninstaller/Bulk-Crap-Uninstaller) with appearance changes only. Scanning, uninstall commands, cleanup, permissions and the update mechanism follow upstream.

Revision 2 adds slim dividers between apps, marked group headings and a selection indicator. It also introduces a new startup screen, rounded sidebar panels and buttons, themed progress indicators and improved contrast for inactive lists and leftover rows. On Windows 11 the app also requests rounded window frames.

[Windows setup checks](https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI/actions/runs/51996881494) run on Windows Server 2022. They cover silent installation, launch and shutdown, switching themes, all 75 presets, custom fonts and reset. The runners have .NET already installed and skip the welcome wizard. The workflow saves screenshots for visual review. [Run the checks again](https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI/actions/workflows/windows-setup.yml) · [Installer source](installer/modern)

## Choose your appearance

Open **View → Appearance**, select **Popular dark**, **Original dark** or **Light presets** in the first dropdown, then choose a palette in the second. The preview updates as you edit. Select **Apply changes** to update the open window immediately. No restart is required.

Each of the **75 presets** remembers its own edits. You can edit several in one session. **Reset preset** restores only the selected preset. **Cancel** discards all edits from this session.

| Tab | What you can change |
| --- | --- |
| Colors | Background, panels and lists, text, links, selection, hover and borders. Selection text switches between black and white for contrast. |
| Categories | Six status colors shared by the list, legend and treemap. The existing color-blind mode has its own palette and takes priority. |
| Fonts | Choose an installed family, size (8–16 pt) and bold or italic styling separately for the interface, menus and toolbars, list rows and column headers. Reset a role to inherit its default. |
| Layout | Slim app separators, row, header and toolbar padding, button border thickness, grid lines and alternating row shading. Full grid lines take precedence over separators. |

**Follow Windows** chooses Light or Dark at startup. **Classic** uses Windows colors, the original **View → Use system theme** option and a separate interface font. Windows High Contrast overrides preset colors. Large fonts can crowd fixed-size dialogs. Native dialogs and helper programs retain their own styling. The editor uses English labels.

The contrast indicator warns when preset text, links or selections drop below 4.5∶1. The preview is a sample. Native controls and the separate color-blind palette may render differently.

## Popular dark

The 25 new presets adapt familiar editor palettes for BCUninstaller. They use distinct text, link, selection and panel colors. The six status colors keep their meanings and take a tint from the preset. The color-blind palette stays independent.

| Look | Presets and palette references |
| --- | --- |
| Bright accents on charcoal or black | [Dracula and Dracula Black](https://github.com/dracula/dracula-theme), [SynthWave 84](https://github.com/robb0wen/synthwave-vscode) |
| Soft pastels | [Catppuccin Mocha, Macchiato and Frappé](https://github.com/catppuccin/catppuccin), [Rosé Pine and Rosé Pine Moon](https://github.com/rose-pine/rose-pine-theme) |
| Cool blues | [Nord](https://github.com/nordtheme/nord), [Tokyo Night, Storm and Moon](https://github.com/folke/tokyonight.nvim), [Night Owl](https://github.com/sdras/night-owl-vscode-theme) |
| Warm and earthy | [Gruvbox Hard and Soft](https://github.com/morhetz/gruvbox), [Kanagawa Wave and Dragon](https://github.com/rebelot/kanagawa.nvim), [Everforest Hard and Soft](https://github.com/sainnhe/everforest) |
| Editor and terminal classics | [GitHub Dark and Dimmed](https://github.com/primer/github-vscode-theme), [One Dark](https://github.com/joshdick/onedark.vim), [Solarized Dark](https://github.com/altercation/solarized), [Ayu Dark and Mirage](https://github.com/ayu-theme/ayu-colors) |

These are independent adaptations. The original 50 presets and their saved edits remain available.

<details>
<summary>Browse the original 25 light and 25 dark presets</summary>

| Light preset | Default font | Dark preset | Default font |
| --- | --- | --- | --- |
| Light | Segoe UI | Dark | Segoe UI |
| Porcelain | Calibri | Midnight | Calibri |
| Linen | Georgia | Espresso | Georgia |
| Mint | Verdana | Evergreen | Verdana |
| Lilac | Segoe UI | Amethyst | Segoe UI |
| Coral | Trebuchet MS | Ember | Trebuchet MS |
| Glacier | Tahoma | Polar Night | Tahoma |
| Sage | Cambria | Pine | Cambria |
| Buttercream | Calibri | Amber Terminal | Consolas |
| Rosewater | Segoe UI | Mulberry | Segoe UI |
| Blueprint | Consolas | Cobalt | Consolas |
| Sea Glass | Arial | Deep Sea | Arial |
| Sandstone | Trebuchet MS | Copper | Trebuchet MS |
| Orchid | Verdana | Neon Plum | Verdana |
| Newsprint | Georgia | Graphite | Georgia |
| Pistachio | Tahoma | Lime | Tahoma |
| Periwinkle | Calibri | Twilight | Calibri |
| Cherry | Arial | Garnet | Arial |
| Harbor | Segoe UI | Storm | Segoe UI |
| Apricot | Cambria | Bonfire | Cambria |
| Eucalyptus | Calibri | Aurora | Calibri |
| Silver | Arial | Titanium | Arial |
| Honey | Verdana | Gold Leaf | Verdana |
| Iris | Trebuchet MS | Velvet | Trebuchet MS |
| Ink | Consolas | OLED | Consolas |

</details>

## Build this fork

On Windows, install Visual Studio 2022 with the .NET desktop and C++ desktop workloads, the .NET 8 SDK and a Windows SDK. From a Visual Studio Developer Command Prompt in the repository root, run `publish.bat`. The project uses Windows COM references and requires the Visual Studio version of MSBuild. See the [Windows build workflow](.github/workflows/ci.yaml) for individual build steps.

The links below point to upstream builds. Installing an upstream update can replace this fork’s interface.

---

## About the upstream project

Bulk Crap Uninstaller (or BCUninstaller) is a free (as in speech) program uninstaller. It excels at removing large amounts of applications with minimal user input. It can clean up leftovers, detect orphaned applications, run uninstallers according to premade lists, and much more! Even though BCU was made with IT pros in mind, it can be used by anyone with a basic understanding of how applications are installed/uninstalled in Windows.

BCU is fully compatible with Windows Store Apps, Steam, Windows Features and has special support for many uninstalling systems (NSIS, InnoSetup, Msiexec, and many other). Check below for a full list of functions.

Bulk Crap Uninstaller is licensed under Apache 2.0 open source license, and can be used in both private and commercial settings for free and with no obligations, as long as no conditions of the license are broken.

[Visit the official homepage](https://www.bcuninstaller.com/) to see the full list of quirks and features!

[Read the online documentation](https://htmlpreview.github.io/?https://github.com/Klocman/Bulk-Crap-Uninstaller/blob/master/doc/BCU_manual.html) if you have any questions or issues (the help file included with all releases). If you didn't find an answer to your question, feel free to [open a new issue](https://github.com/Klocman/Bulk-Crap-Uninstaller/issues/new).

## Upstream downloads
You can get the latest version from the releases page. Alternatively you can download it from one of these hosts:
- [Download from dAppCDN](https://dappcdn.com/download/utilities/bulk-crap-uninstaller)
- [Download from SourceForge](https://sourceforge.net/projects/bulk-crap-uninstaller/)
- [Download from FossHub](https://www.fosshub.com/Bulk-Crap-Uninstaller.html)

#### What are the different variants?
- Setup - Installs BCU as a normal application. If your system is missing the required .NET runtime, it is automatically installed as well.
- Portable - Self-contained version that does not require the .NET runtime to run. It includes a runtime which is why the file size is so large.
- net - Stand-alone portable version that requires the .NET runtime to be installed. Much smaller file size than the full Portable version.

#### Nightly builds
If you want to get the latest features and fixes as soon as they are available, you can download a nightly build from the [actions page](https://github.com/Klocman/Bulk-Crap-Uninstaller/actions/workflows/ci.yaml).

## System requirements
#### BCUninstaller v6
- Earliest supported OS: Windows 10 (may work on Windows 7)
- Requirements: .NET 8 desktop runtime (not needed for portable)

To get this version download the latest release from the links below.

_*Note: Since none of the supported systems have x86 versions, v6 releases no longer include an x86 build. If you need one you can still compile it yourself, or you can use the AnyCPU build instead._

#### BCUninstaller v5
- Earliest supported OS: Windows 7 SP1 with all Platform Updates (KB2670838, KB2533623, etc.)
- Requirements: .NET 6 desktop runtime (not needed for portable)

If you get a DLL error on startup then try running Windows Update. If you get a framework error, install .NET6 either manually or through Windows Update.

To get this version download the [latest available 5.x release](https://github.com/Klocman/Bulk-Crap-Uninstaller/releases/tag/v5.9).

_*Note: The Portable version does not require the .NET6 runtime to be installed, since it is included (that's why the portable version is so large)._

#### BCUninstaller v1 - v4
- Earliest supported OS: Windows XP (XP support may be dodgy in later releases)
- Requirements: .Net Framework 4.5 (some versions can run on .Net Framework 3.5 with reduced functionality)

Make sure you have .Net Framework 4.5 installed with all available updates for your system (it is not installed on XP by default).

To get this version compile the [legacy 4.x branch](https://github.com/Klocman/Bulk-Crap-Uninstaller/tree/legacy-4.x) or download the [latest available 4.x release](https://github.com/Klocman/Bulk-Crap-Uninstaller/releases/tag/v4.16).

## How can I help?
Please check the [contribution](CONTRIBUTING.md) notes!

## Compiling
Development is done on Visual Studio 2022. The solution should just load and build without doing anything extra, provided necessary VS features are installed.
The installer is compiled with InnoSetup v6.4. To make a release you have to first run the `publish.bat` script.

## Screenshots
![preview](../gh-pages/assets/1.png)
![preview](../gh-pages/assets/4.png)
