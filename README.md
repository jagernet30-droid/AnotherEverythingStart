# AnotherEverythingStart

**A free, open-source, 1:1 native Windows 11 Start Menu & Search replacement powered by [Voidtools Everything](https://www.voidtools.com/).**

If you love **Voidtools Everything's `<1ms` instant file search** but hate its retro Win32 spreadsheet UI — and don't want a floating macOS Spotlight clone (Flow Launcher / PowerToys Run), a separate taskbar toolbar (EverythingToolbar), or a paid Start Menu suite (\$7 Stardock Start11) — **AnotherEverythingStart** puts the Everything search engine directly inside a **pixel-accurate Windows 11 Fluent Acrylic Start Menu**.

![Voidtools Everything UI vs AnotherEverythingStart](assets/compare-everything-ui.png)

### EverythingToolbar vs AnotherEverythingStart

EverythingToolbar is great for file search, but it's a separate search flyout that doesn't search Windows Settings or replace the Start Menu. AnotherEverythingStart gives you the full native Start Menu, Windows Settings, Microsoft Store apps, and Everything in one unified window.

![EverythingToolbar vs AnotherEverythingStart](assets/compare-everythingtoolbar.png)

## 1:1 Native Windows 11 Start Menu — Real Screenshots

No weird custom themes or "Walmart Windows" layouts. AnotherEverythingStart automatically imports your **real Windows 11 Pinned apps**, **Recent files & Recently added apps**, **Windows Accent Color**, and **Light/Dark mode** with real DWM frosted Acrylic blur.

![Native Windows 11 Start Menu vs AnotherEverythingStart](assets/compare-start-menu.png)

### Instant `<1ms` Search: Everything Files + Windows Settings + All Apps

Searching in Windows 11 shouldn't force you to choose between **local files** (Voidtools Everything) and **Windows Settings / Microsoft Store apps** (Windows Search). AnotherEverythingStart combines all three in one native Windows 11 Search layout with instant full paths, grouped/flat toggle, and a slim right-side preview pane (including image thumbnails).

![Native Windows 11 Search vs AnotherEverythingStart](assets/compare-windows-search.png)

## How It Compares

| Feature | AnotherEverythingStart | Voidtools Everything | EverythingToolbar | Stardock Start11 | PowerToys Run / Flow Launcher |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **1:1 Windows 11 Start Menu UI** | **Yes** | No (Win32 table) | No (separate flyout) | Yes | No (Spotlight bar) |
| **Instant `<1ms` Everything File Search** | **Yes** | Yes | Yes | Yes (limited sorting) | Plugin required |
| **Searches Windows 11 Settings & Control Panel** | **Yes (65+ pages)** | No | No | Partial | Plugin required |
| **Searches Win32 + Microsoft Store (UWP) Apps** | **Yes** | No | No | Yes | Yes |
| **Hijacks `Win`, `Win + S`, & Taskbar Start/Search** | **Yes (all monitors)** | No | Partial (`Win + S` only) | Start button only | Shortcut only |
| **Zero `explorer.exe` Injection (Nilesoft/Windhawk safe)** | **Yes** | Yes | Known Win11 shell conflicts | Modifies shell | Yes |
| **Price & License** | **Free & Open Source (MIT)** | Freeware | Free (MIT) | Paid (\$7+) | Free |

## Key Features

- **1:1 Windows 11 Start Menu Home** — automatically imports your real Windows 11 Pinned apps in exact order (via `Export-StartLayout`), live-refreshing Recent files + `Recently added` apps with `Show all >`, collapsible most-used `All` dropdown, and real Windows Settings + Power menu in the footer.
- **Native Search Mode (`Win + S` / Taskbar Search)** — clicking the taskbar Search bar or pressing `Win + S` opens directly into Search mode pre-filled with your Top apps and Recent files; clicking Start or pressing `Win` opens Home.
- **Everything-Powered Search (`<1ms`)** — queries Voidtools Everything via `Everything64.dll` with relevance ranking (exact > prefix > word boundary), default system-noise exclusions (`WinSxS`, `DriverStore`, `$Recycle.Bin`, `Temp`), full file paths, 1-click launch, and right-click Fluent context menu (`Open`, `Run as administrator`, `Open file location`, `Pin/Unpin`, `Move left/right/front`, `Remove from list`, `Copy full path`, `Properties`).
- **True Multi-Monitor & Fullscreen Game Friendly** — hijacks Start & Search buttons across primary and secondary monitors, reveals the taskbar natively over fullscreen/borderless games via `ITaskbarList2`, never breaks `Win + Shift + S` / `Win + E` / `Win + R` / `Alt + Tab`, and hides cleanly from `Alt + Tab`.
- **Built-in Update Checker** — silently checks GitHub Releases on startup and offers 1-click in-app updates (or manual check via `•••` → **Check for updates** and the system tray).
- **Safe & 100% Reversible** — zero `explorer.exe` DLL injection (safe alongside Nilesoft Shell and Windhawk), auto-healing hooks after sleep/wake, and a 1-click **"Restore Windows default Start Menu"** toggle in both the `•••` menu and system tray.

## Installation

1. Download the latest **`AnotherEverythingStart-Setup-X.Y.Z.exe`** from [**GitHub Releases**](https://github.com/jagernet30-droid/AnotherEverythingStart/releases/latest).
2. Run the installer — if **Voidtools Everything** isn't installed yet, the installer automatically installs and starts it via `winget`.
3. Press **`Win`**, **`Win + S`**, or click your Windows 11 taskbar **Start** / **Search** button.

## FAQ

**Does this replace or modify Windows system files (`explorer.exe`)?**  
No. It runs as a lightweight standalone WPF app (`AboveNormal` priority) using standard Windows hooks and DWM Acrylic. You can pause it anytime with 1 click or uninstall cleanly to return immediately to stock Windows 11.

**Why does it need Voidtools Everything?**  
Voidtools Everything maintains a near-zero-CPU NTFS Master File Table (MFT) index that returns results in under 1 millisecond. AnotherEverythingStart acts as a native Windows 11 Fluent UI frontend for Everything while adding Windows Settings, Microsoft Store apps, and Start Menu pins.

**Does it work with Windows 11 Light Mode, Dark Mode, and Accent Colors?**  
Yes — it reads your live Windows 11 theme (`SystemUsesLightTheme` / `ColorPrevalence` / `AccentColor`) and applies real frosted Acrylic blur automatically.

## Building from Source

Requires **.NET 6.0 SDK** (x64) on Windows 11 and [Inno Setup 6](https://jrsoftware.org/isinfo.php) (optional, for the installer):

```powershell
# Build Release binary
dotnet build -c Release

# Publish self-contained win-x64 build
dotnet publish -c Release -r win-x64 --self-contained true -o publish

# Build Windows Setup installer (requires Inno Setup 6)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer.iss
```

## License

MIT License — see [LICENSE](LICENSE).  
*Note: Voidtools Everything is third-party freeware by David Carpenter and is installed separately from [voidtools.com](https://www.voidtools.com/) / `winget`.*
