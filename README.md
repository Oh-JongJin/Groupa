<p align="center">
  <img src="docs/groupa_icon.png" alt="Groupa" width="112" />
</p>

<h1 align="center">Groupa</h1>

<p align="center">
  A launcher that keeps your favorite apps behind one taskbar icon
</p>

<p align="center">
  <a href="README_kor.md">한국어</a> | <b>English</b> | <a href="https://oh-jongjin.github.io/Groupa/en/">Website</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/macOS-13%2B-000000?logo=apple" alt="macOS 13+" />
  <img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="License" />
</p>

![Groupa](docs/howtouse.gif)

## Features
- Click the Groupa icon on the taskbar and your app list pops up right above it
- Apps, files, folders and web addresses, sorted into groups
- Launch from the keyboard (`1`–`9`, arrow keys, `Enter`)
- Global hotkey, start with Windows
- Dark/light theme, English/Korean
- New-version notice (one-click update on Windows)
- A single exe, nothing to install (Windows)

## Install

### Windows
1. Download `Groupa_vX.Y.Z_Windows.zip` from [Releases](https://github.com/Oh-JongJin/Groupa/releases/latest) and unzip it anywhere
2. Drag `Groupa.exe` to the taskbar to pin it
3. Click the icon on the taskbar

### macOS (13 or later)
1. Download `Groupa_vX.Y.Z_macOS.zip` from [Releases](https://github.com/Oh-JongJin/Groupa/releases/latest) and unzip it
2. Open `Groupa.app` and click **Install** when it asks to install into the Applications folder (or move it there yourself)
3. Click the Groupa icon in the menu bar

### Code signing
Groupa is not code-signed, so a warning may appear the first time you run it.
- **Windows**: in "Windows protected your PC", click **More info → Run anyway**
- **macOS**: **System Settings → Privacy & Security → Open Anyway**

Release files are built only by GitHub Actions ([release.yml](.github/workflows/release.yml)) from the source in this repository.

## Usage
- **Add and arrange apps**: **Group Settings** at the bottom of the popup (on Windows you can also drop files in)
- **Hotkey, theme, language**: **Preferences** at the bottom of the popup
- **Close**: `Esc` or click outside the popup

| Key | Action |
| --- | --- |
| `1` – `9` | Launch the 1st–9th app (the number on the right of the popup) |
| `↑` `↓` / `Enter` | Move / launch |
| `←` `→` | Switch group |
| `Ctrl+Z` | Bring back the item you just removed |
| Type | Find apps by name in every group. `Enter` launches the top result, `Esc` clears the search |

## Updates
When a new version is out, an update button appears at the bottom of the popup. You can also check right away with **Check now** in Preferences.
- **Windows**: the button downloads the new version, replaces this one and restarts. Your settings and taskbar pin stay.
- **macOS**: the button opens the release page. Open the downloaded `Groupa.app` and it asks to replace the Groupa you have with the new version.

## Privacy
Groupa collects no user information. It goes online only to check for and download updates, and only to GitHub (you can turn this off in Preferences). Your settings and app list stay on your computer.

## Uninstall
1. Turn off **Start with Windows** in Preferences (on macOS, **Open at Login**) and quit Groupa
2. Delete `Groupa.exe` (on macOS, `Groupa.app`)
3. To remove your settings too, delete `%LOCALAPPDATA%\Groupa` (on macOS, `~/Library/Application Support/Groupa`)

<details>
<summary><b>Settings files</b></summary>

Stored in `%LOCALAPPDATA%\Groupa` (on macOS, `~/Library/Application Support/Groupa`). Usually you change them in the Group Settings and Preferences windows.

**`config.json`**: groups and apps

```json
{
  "groups": [
    {
      "group_name": "Groupa",
      "apps": [
        { "name": "", "path": "C:\\Windows\\System32\\notepad.exe" },
        { "name": "", "path": "https://github.com" }
      ]
    }
  ]
}
```

- `name`: leave empty for an automatic name
- `path`: full path, file name (looked up in PATH), folder or URL

**`preferences.json`**: preferences

| Key | Description | Default |
| --- | --- | --- |
| `theme` | `system` / `dark` / `light` | `system` |
| `language` | `system` / `ko` / `en` | `system` |
| `background_enabled` | Stay in the tray (popup opens faster, Windows) | `false` |
| `start_with_windows` | Start with Windows (takes effect when changed in Preferences) | `false` |
| `hotkey_enabled` | Global hotkey | `false` |
| `hotkey_modifiers`, `hotkey_key` | Hotkey combination (`G`, `F1`, `D1`, `Space`, …) | `Ctrl+Shift` + `G` |
| `popup_position` | Where the hotkey opens the popup: `taskbar` / `cursor` | `taskbar` |
| `update_check_enabled` | Look for a new version about once a day | `true` |

**`error.log`** (Windows): unexpected errors. If one ends Groupa while it runs in the background, Groupa restarts itself. Attaching the log helps when you report a problem, but file paths in it may contain your Windows user name, so check it before posting.
</details>

<details>
<summary><b>Build from source</b></summary>

```bash
# Windows (.NET 8 SDK)
dotnet publish -c Release -r win-x64

# Windows tests
dotnet test tests/Groupa.Tests

# macOS (Xcode)
cd macos && ./build.sh

# macOS tests
cd macos && swift test
```
</details>

## License
[MIT](LICENSE)
