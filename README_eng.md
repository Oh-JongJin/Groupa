# Groupa

<p align="center">
  <a href="README.md">한국어</a> | <b>English</b>
</p>

<p align="center">
  <img src="docs/groupa_icon.png" alt="Groupa Icon" width="128" />
</p>

<p align="center">
  <b>Windows Taskbar Quick Launcher</b>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-blue?logo=dotnet" alt=".NET 8" />
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="License" />
</p>

---

Pin it to your taskbar — click to pop up a list of your favorite apps, just like a jump list.

## Demo
![Groupa Demo](docs/howtouse.gif)

## Features
- Popup appears right above the taskbar icon (multi-monitor and centered taskbars supported)
- Organize apps into multiple groups
- Add apps, files, folders, and URLs
- Dark/light themes — follows Windows live while running, with high contrast support
- Auto-detects OS display language (English / 한국어)
- Theme and language can be set in Preferences and apply as soon as you save
- Open the popup with a global hotkey (background mode)
- Start with Windows (in background mode: starts in the tray without opening the popup)
- If an unexpected error ends Groupa while it runs in the background, it restarts itself and tells you with a notification (details in `error.log`)
- When a new version is out, the popup shows an update button — one click downloads it, replaces the exe and restarts (see [Updates](#updates))
- Single exe, no installation required

### Popup
- Fully usable from the keyboard (see shortcuts below)
- Quick delete with the ✕ button on an item — undo for 6 seconds
- Empty groups show guidance and an Add App button
- Close with `Esc`, a click outside, or another click on the taskbar icon

### Group Settings
- Drag files in from Explorer to add them, drag items to reorder
- [Add ▾] menu for app or file / folder / URL
- Right-click item menu, rename (leave empty to restore the automatic name)
- Built-in Windows apps such as Calculator and Notepad show their Start menu name automatically

## Keyboard Shortcuts
**Popup**

| Key | Action |
| --- | --- |
| `↑` / `↓` | Move between items |
| `Enter` | Launch the selected item |
| `1` – `9` | Launch the item at that position |
| `←` / `→`, `Ctrl+Tab` / `Ctrl+Shift+Tab` | Switch groups |
| `Ctrl+Z` | Undo a quick delete |
| `Esc` | Close the popup |

**Group Settings**

| Key | Action |
| --- | --- |
| `F2` | Rename |
| `Del` | Remove the item |
| `Alt+↑` / `Alt+↓` | Reorder |

## Installation
**Requirements**
- Windows 10 or later (64-bit)

**How to Use**
1. Download the latest `Groupa_vX.Y.Z_Windows.zip` from [Releases](https://github.com/Oh-JongJin/Groupa/releases)
2. Extract to any folder
3. Move `Groupa.exe` to the taskbar
4. Click on the taskbar to use

> `Groupa.exe` is not code-signed, so the first launch may show a **Windows protected your PC** window. Click **More info → Run anyway** to start it; it will not appear again. See [Code signing](#code-signing) below.

**Uninstalling**

Groupa is a single exe without an installer; these steps remove it completely.
1. If `Start with Windows` is on, turn it off in Preferences and save (this removes the startup entry)
2. If it is running in the background, exit it (right-click the tray icon → **Close**), and unpin it from the taskbar
3. Delete `Groupa.exe`
4. To remove settings and caches as well, delete the `%LOCALAPPDATA%\Groupa` folder

## Updates
- Groupa checks GitHub for the latest release about once a day. Turn this off with **Check for updates automatically** in Preferences.
- To check right away, click **Check now** in Preferences. If a newer version exists, the button becomes **Update to vX.Y.Z**; click it to update.
- When a newer version exists, an **Update to vX.Y.Z** button appears at the bottom of the popup. Nothing is downloaded or installed until you click it.
- Clicking it downloads `Groupa_vX.Y.Z_Windows.zip`, verifies its size and SHA-256, replaces `Groupa.exe` and restarts. The path stays the same, so the taskbar pin and your settings are kept.
- The previous exe is renamed to `Groupa.old.exe` and deleted automatically on the next start.
- If it fails (offline, folder not writable, …) the current version is left in place and a button opens the release page.
- macOS checks the same way (automatically and with **Check now**) but does not replace the app itself: the button becomes **Download vX.Y.Z** and opens the release page (see [macOS](#macos) below).

## Build from Source
```bash
git clone https://github.com/Oh-JongJin/Groupa.git
cd Groupa
dotnet publish -c Release -r win-x64
```

Output: `bin/Release/net8.0-windows/win-x64/publish/Groupa.exe`

## macOS
A macOS build ships alongside Windows from v1.4.0. Click the menu bar icon to get the same popup.

**Requirements**
- macOS 13 or later (Apple Silicon / Intel)

**How to Use**
1. Download `Groupa_vX.Y.Z_macOS.zip` from [Releases](https://github.com/Oh-JongJin/Groupa/releases)
2. Unzip and move `Groupa.app` to the Applications folder
3. If macOS warns about an unidentified developer on first launch, go to **System Settings → Privacy & Security → Open Anyway**
4. Click the Groupa icon in the menu bar (right-click: Group Settings / Preferences / Quit)

**Differences from the Windows version**
- The popup appears below the menu bar icon instead of above the taskbar
- Group Settings has no drag-in from Finder (use the [Add ▾] menu)
- Reorder with `Option+↑` / `Option+↓`; `Cmd+Z` also undoes a quick delete
- Settings files are stored in `~/Library/Application Support/Groupa` in the same format
- It always stays in the menu bar, so the `background_enabled` and `start_with_windows` settings are not used (the global hotkey still works)
- To open it when you log in, turn on **Open at Login** in Preferences. This is registered in macOS Login Items, not stored in `preferences.json`
- A hotkey that another app also uses still registers. A combination that can't be a hotkey here (e.g. `Tab` set on Windows) is shown at the bottom of the popup and in the menu bar icon's tooltip
- When a new version exists, the bottom of the popup and the **Check now** button in Preferences show **Download vX.Y.Z**, which opens the release page. The app is not replaced for you: replace the one in Applications with the downloaded `Groupa.app` (your settings are kept)

**Build from source** (requires Xcode)
```bash
cd macos
./build.sh
```

Output: `macos/build/Groupa.app`

## Configuration
Settings files are stored in `%LOCALAPPDATA%\Groupa` (auto-generated on first run). Normally you edit them through the Group Settings and Preferences windows.

**`config.json`** — groups and apps

```json
{
  "groups": [
    {
      "group_name": "Groupa",
      "apps": [
        { "name": "", "path": "C:\\Windows\\System32\\notepad.exe" },
        { "name": "", "path": "calc.exe" },
        { "name": "", "path": "https://github.com" }
      ]
    }
  ]
}
```

- `name` — Leave empty for auto-detection (follows OS language), or set a custom name
- `path` — Full path, filename (searches PATH automatically), folder, or URL
- The older single-group format (`group_name` + `apps`) is converted automatically

**`preferences.json`** — preferences

| Key | Values | Default |
| --- | --- | --- |
| `theme` | `system` / `dark` / `light` | `system` |
| `language` | `system` / `ko` / `en` | `system` |
| `background_enabled` | Stay resident in the tray (popup opens faster) | `false` |
| `start_with_windows` | Start without the popup when you sign in to Windows (background mode only). Change it in the Preferences window: that is what adds or removes the startup entry | `false` |
| `hotkey_enabled` | Global hotkey (always runs in background while on) | `false` |
| `hotkey_modifiers`, `hotkey_key` | Hotkey combination. Key names: `G`, `F1`, `D1` (the 1 key), `Space`, … | `Ctrl+Shift` + `G` |
| `popup_position` | Where the popup opens from the hotkey: `taskbar` (above the taskbar icon) / `cursor` (at the mouse cursor) | `taskbar` |
| `update_check_enabled` | Check for a new release about once a day and show an update button in the popup | `true` |

> Opening from the taskbar or tray icon always places the popup above the icon, regardless of `popup_position`.
>
> A hotkey that another program already uses can't be registered. The Preferences window says so before saving; if it fails while running, a notification and the tray icon's tooltip say so.
>
> Unexpected errors are written to `error.log` in the same folder (renamed to `error.old.log` past about 512 KB). So that the same error can't end it over and over, Groupa is not restarted if it ends within a minute of starting, or within 10 minutes of restarting itself. Attaching the log helps when you report a problem. File paths in it may contain your Windows user name (`C:\Users\name\...`): check it, and remove that if needed, before posting it in a public issue.
>
> Before deleting Groupa.exe while `Start with Windows` is on, turn the option off in Preferences first (this removes the startup entry).

## Tech Stack
- .NET 8.0 / WPF
- Windows 11 Fluent Design (Mica backdrop, rounded corners)
- Shell32 `SHGetFileInfoW` for icon extraction
- UI Automation API for taskbar detection
- DWM `DwmSetWindowAttribute` for theme switching

## Code signing
Neither the Windows `Groupa.exe` nor the macOS `Groupa.app` is code-signed, so the first launch may show a SmartScreen warning on Windows or an "unidentified developer" warning on macOS.

- Release files are built only from the source in this repository by GitHub Actions ([release.yml](.github/workflows/release.yml)). No manually built files are uploaded.
- If you prefer to verify it yourself, you can build it from source as described in [Build from Source](#build-from-source).
- Privacy: see [Privacy policy](#privacy-policy) below

## Privacy policy
Groupa collects no user information and never sends your app list or settings anywhere. It connects to the network by itself in only two cases, both to GitHub.

- **Update check**: about once a day it reads this repository's latest release from `api.github.com`. The request carries only the app name and version (e.g. `Groupa/1.5.0`). Turn off **Check for updates automatically** in Preferences and it no longer connects.
- **Update download**: only when you click the update button in the popup, the release file is downloaded from `github.com` (on macOS the release page opens in your browser instead).

These connections are subject to the [GitHub Privacy Statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) (as with any web request, GitHub can see the IP address it comes from). Settings and the app list are stored only on your computer (`%LOCALAPPDATA%\Groupa`; on macOS `~/Library/Application Support/Groupa`). The Windows error log (`error.log`) also stays in that folder and is never sent anywhere.

## License
MIT License
