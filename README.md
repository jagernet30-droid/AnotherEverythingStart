# AnotherEverythingStart

*Yes, another vibecoded app catered to your hyper-specific needs — a 1:1 Windows 11 Start Menu powered by Voidtools Everything.*

![AnotherEverythingStart Cover](assets/00-main-cover.png)

## Why This Exists
Windows 11 Search still shoves Bing results in your face and misses your own local folders. Voidtools Everything is instant, but lives in a separate retro window you forget exists — and paying \$7 for Start11 just to look native felt silly.

So this replaces your Windows 11 Start Menu & Search with a **1:1 frosted Acrylic Windows 11 UI** backed by **Everything (`<1ms`)**, **Windows Settings**, and **all Win32 + Microsoft Store apps** — free and open source.

![Side-by-Side Comparison](assets/02-comparison.png)

## Highlights
- **1:1 Windows 11 Look** — live Windows Accent Color + automatic Light/Dark mode, real frosted Acrylic blur, 8-column Pinned grid, compact Recent files, collapsible most-used `All` dropdown, and real Windows Settings + Power menu in the footer.
- **Instant `<1ms` Search** — queries [Voidtools Everything](https://www.voidtools.com/) alongside 65+ Windows 11 `ms-settings:` / Control Panel pages and `shell:AppsFolder` (Microsoft Store / UWP apps).
- **Zero-Flash & Multi-Monitor** — cleanly intercepts `Win`, `Win + S`, and taskbar **Start** & **Search** clicks across all monitors (doesn't break `Win + Shift + S`, `Win + E`, `Win + R`, etc.).
- **Safe & Reversible** — zero `explorer.exe` DLL injection (no Nilesoft Shell / Windhawk conflicts), auto-healing hooks after sleep/wake, and a 1-click **"Restore Windows default Start Menu"** option in the `•••` menu and tray.

![Adaptive Themes & Multi-Monitor](assets/06-adaptive-themes.png)

## Installation
1. Download **`AnotherEverythingStart-Setup-1.0.0.exe`** from [Releases](../../releases).
2. Run the installer — if Voidtools Everything isn't installed yet, the installer automatically installs and starts it via `winget`.
3. Press **`Win`** or click your taskbar Start / Search button.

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
*Note: Voidtools Everything is third-party freeware by David Carpenter and is installed separately from voidtools.com / winget.*
