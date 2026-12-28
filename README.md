<p align="center">
  <img src="docs/assets/icon-240.png" alt="" width="96" />
</p>

<h1 align="center">Groupa</h1>

<p align="center">
  <b>One icon on the taskbar is enough.</b><br />
  It keeps your apps, files, folders and web addresses, ready to open with a number key or by name.
</p>

<p align="center">
  <a href="https://oh-jongjin.github.io/Groupa/en/"><b>Website</b></a> ·
  <a href="https://github.com/Oh-JongJin/Groupa/releases/latest"><b>Download</b></a> ·
  <a href="#install">Install</a> ·
  <a href="#keyboard">Keyboard</a> ·
  <a href="README_kor.md">한국어</a>
</p>

<p align="center">
  <a href="https://github.com/Oh-JongJin/Groupa/releases/latest"><img src="https://img.shields.io/github/v/release/Oh-JongJin/Groupa?label=latest&amp;color=1667d9" alt="Latest version" /></a>
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/macOS-13%2B-000000?logo=apple" alt="macOS 13+" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="MIT license" /></a>
</p>

<p align="center">
  <a href="https://oh-jongjin.github.io/Groupa/en/"><img src="docs/howtouse.gif" alt="Clicking the Groupa icon on the taskbar opens the app list above it, and clicking an app opens it. Then the hotkey opens the list and a number key launches an app, the arrow keys switch groups, and typing a name finds an app that Enter launches." width="860" /></a><br />
  <sub>An illustration, not a recording. You can try it yourself on the <a href="https://oh-jongjin.github.io/Groupa/en/">website</a>.</sub>
</p>

## Features

- **Launch from one icon**: click the icon on the taskbar (the menu bar on macOS) and your list opens. The numbers on the right of the list are the keys.
- **Type to find**: start typing while the popup is open and every group is searched by name.
- **Groups**: one for work, one for code. Groups appear as tabs, and `←` `→` switch between them.
- **Apps, files, folders and web addresses**: add documents, folders and web addresses as well as programs. On Windows you can drop them onto the window.
- **Global hotkey**: choose a key combination and it opens the popup whatever program you are in.
- **Dark or light, English or Korean**: choose in Preferences, or let Groupa follow your system settings.
- **No data collected**: your settings and app list stay on your computer. Groupa goes online only to check for and download updates, only to GitHub, and you can turn that off.

## Screenshots

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot_dark.png" />
    <img src="docs/screenshot_light.png" alt="The Groupa popup on Windows. On the left, groups as tabs and a number key beside each app, with one row picked by keyboard. On the right, a search that lists matches from every group." width="760" />
  </picture>
</p>
<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot_settings_dark.png" />
    <img src="docs/screenshot_settings_light.png" alt="The Group Settings window with the apps of a group, and the Preferences window with theme, language, hotkey and update settings." width="760" />
  </picture><br />
  <sub>The Windows app, with a sample list.</sub>
</p>

## Install

There is no installer. Download from the [latest release](https://github.com/Oh-JongJin/Groupa/releases/latest), extract and run.

**Windows 10 / 11**

1. Download `Groupa_vX.Y.Z_Windows.zip` and extract it to a folder of your choice.
2. Drag `Groupa.exe` onto the taskbar to pin it.
3. Click the icon on the taskbar.

**macOS 13 or later**

1. Download `Groupa_vX.Y.Z_macOS.zip` and extract it.
2. Open `Groupa.app` and choose **Install** when it asks to move itself to the Applications folder.
3. Click the Groupa icon in the menu bar.

**On first run**

- Groupa is not code-signed, so a warning may appear.
  - Windows: in the "Windows protected your PC" window, choose **More info → Run anyway**
  - macOS: **System Settings → Privacy & Security → Open Anyway**
- The Windows version needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). On a PC without it, a prompt to install it appears.
- Release files are built only by GitHub Actions ([release.yml](.github/workflows/release.yml)) from the source in this repository.

## Keyboard

These keys work while the popup is open.

| Key | Action |
| --- | --- |
| `1` – `9` | Launch the 1st to 9th app |
| `↑` `↓` / `Enter` | Move / launch |
| `←` `→` | Switch groups |
| `Ctrl+Z` | Bring back the item you just removed |
| Typing | Search every group by name. `Enter` launches the top result |
| `Esc` | Clear the search, close the popup |

To add or arrange apps, open **Group Settings** at the bottom of the popup. For the hotkey, theme and language, open **Preferences**.

## More

Frequently asked questions are on the [website](https://oh-jongjin.github.io/Groupa/en/#faq).

<details>
<summary><b>Updates</b></summary>

When a new version is out, an update button appears at the bottom of the popup. You can also check right away with **Check now** in Preferences.

- **Windows**: the button downloads the new version, replaces this one and restarts. Your settings and taskbar pin stay.
- **macOS**: the button opens the release page. Open the downloaded `Groupa.app` and it asks to replace the Groupa you have with the new version.
</details>

<details>
<summary><b>Uninstall</b></summary>

1. Turn off **Start with Windows** in Preferences (on macOS, **Open at Login**) and quit Groupa.
2. Delete `Groupa.exe` (on macOS, `Groupa.app`).
3. To remove your settings too, delete `%LOCALAPPDATA%\Groupa` (on macOS, `~/Library/Application Support/Groupa`).
</details>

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
