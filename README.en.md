<p align="center">
  <img src="src/AdbManager/Assets/AppIcon.png" width="96" alt="ADB Manager">
</p>

<h1 align="center">ADB Manager</h1>

<p align="center">
  <b>Debloat Android TV, Google TV and Android phones from Windows — remove ads and bloatware without root.</b><br>
  Uninstall, disable (freeze) and install apps over ADB, block ads and telemetry, undo any change.
</p>

<p align="center">
  <a href="https://github.com/beliy26/AdbManager/releases/latest"><b>⬇ Download for Windows (x64 / ARM64)</b></a> ·
  <a href="https://beliy26.github.io/AdbManager/">Website</a> ·
  <a href="README.md">Русский</a> ·
  <a href="LICENSE">MIT</a>
</p>

ADB Manager is a free, open-source ADB GUI for Windows 10/11 (WinUI 3). It connects to a smart TV, TV box or phone
over USB or Wi-Fi, lists every app with its real name and icon, and tells you what is safe to disable: ad services and
telemetry of Google TV, TCL, Xiaomi (PatchWall), Sony, Philips, Hisense, Haier, Fire TV, Yandex TV, Salute TV, plus phone
bloatware from Samsung, Xiaomi and OPPO. Critical system packages are protected, the device state is backed up before the
first change, and everything can be rolled back. No installation and no command line — unzip and run `AdbManager.exe`.
The interface is available in English and Russian.

![Main window: package advice, check boxes for bulk actions, devices found on the network](docs/images/screenshot.png)

## Getting started

1. Download the archive from the [latest release](https://github.com/beliy26/AdbManager/releases/latest)
   (`win-x64` for a regular PC, `win-arm64` for Snapdragon) and unzip it.
2. On the device, enable Developer options (tap the build number 7 times) and USB debugging or network debugging.
3. Run `AdbManager.exe`, connect over USB, by `IP:5555` or with “Find on network”, and accept “Allow debugging?” on the device.
4. “Mark → Recommended to disable” → “Freeze”. If something goes wrong — “… → Undo changes”.

## Features

**Connection**
- USB devices appear automatically; Wi-Fi via `adb connect IP:port`; pairing by code for Android 11+ wireless debugging.
- “Wi-Fi mode” switches a USB-connected phone to `adb tcpip 5555` and connects to it over the network.
- **Find on network** scans the home network for open adb port 5555 and devices announced over mDNS; warns when a VPN on the PC blocks the connection.
- Device type (phone, tablet, TV) is detected automatically; one device is connected at a time.
- Warns when the device accepts network debugging without confirmation (`ro.adb.secure=0`).

**Apps**
- Table of installed apps with **name and icon**, package, state, advice, type and size; sorting and search.
- **Install APK** — file picker or drag and drop, `-d`, `-g`, split APKs. Checks free space first and clears the app cache (`pm trim-caches`) if needed; errors are shown as one readable line.
- **Uninstall** (system apps — for the current user only, restorable), **freeze** (`pm disable-user`), enable apps stopped by Android as unused.
- Check boxes and bulk actions; **selection presets** with export and import; save APKs to the PC; copy the app list as a prompt for an LLM.

**Ad and telemetry removal**
- **Advice column** — “Can be disabled”, “Optional”, “Keep”, “Protected”. The advice draws on [ChistyTV](https://github.com/by-sonic/chistytv), our phone bloatware list, and [CleanYourTV](https://github.com/Gathin23/cleanyourtv), which contributes 1,929 packages from 552 TV and streaming-device lists.
- **Protection**: critical system packages, the only home screen and TV inputs (HDMI/AV/tuner) can't be frozen or removed. **Expert mode** lifts the protection after a warning.
- **Privacy audit** — the system voice assistant, apps that used the microphone, known ACR and telemetry.
- **Private DNS** — AdGuard, AdGuard Family or a custom server; if DNS-over-TLS is blocked by the provider, the previous DNS is restored automatically. The check asks for a fresh name (not from the device cache) and, on Android 10+, Android's own network validation.

**Backup and undo**
- Packages, `getprop` and system settings are saved before the first change; every action goes to a journal. Freezing is recorded before the adb command, including in the journal on the TV, so it can be undone even if the connection drops.
- “Undo changes” reverts freezing, removal of system apps, DNS and home screen changes, then verifies that the apps were really enabled; what was not stays in the journal for another try. On TVs the list of frozen packages is mirrored to the device in ChistyTV's format, so it can be undone from another PC too.
- “Check after a firmware update” finds what the update brought back.

**For TVs**
- **TV launcher** — install [Projectivy Launcher](https://github.com/spocky/miproja1), [LTvLauncher](https://github.com/leanbitlab-org/LtvLauncher), or [CleanYourTV Launcher 3.6](https://github.com/by-sonic/chistytv/releases/tag/android-v1.0.10) (Android TV 8 or later, with SHA-256 verification) and make it the home screen. Undo can return the Home button to the stock launcher even when the change is missing from the local journal.
- **TV keyboard** — use “Install keyboard…” to download [LeanKey](https://github.com/yuliskov/LeanKeyboard/releases) from GitHub or select a standalone Gboard APK. The app checks publisher certificates across all signing schemes present in the APK. The install dialog lets you make it the default keyboard. Undo can restore the previous keyboard.
- Device screenshot to PNG.
- **Device status** (“… → Device status…”): model, Android version and security patch, chipset and screen; CPU load, core frequencies and the busiest processes; RAM, free space, battery and temperatures. Can refresh automatically every 3 seconds.

**AI agents (MCP)**
- “… → Agents (MCP)…” turns on an [MCP server](https://modelcontextprotocol.io) at `http://localhost:47037/mcp`: while the app is open, Claude Code, Cursor, VS Code, OpenCode and other agents can work with the selected device — list devices and apps with advice, freeze, enable, uninstall, install APKs, read the change journal, take a screenshot, check device status (model and Android version, CPU load and the busiest processes, memory, free space, battery, temperatures).
- The same rules as for the buttons: protected packages, the only home screen and TV inputs are off limits (expert mode does not apply to agents), a backup is made before changes, every action is journaled, and “Undo changes” reverts agent actions too.
- The dialog includes setup commands and configuration examples for Codex, OpenCode, Claude Code, Claude Desktop, GigaCode CLI, and VS Code. The server accepts connections from this computer only.

**Other**
- “… → About” shows the version (also in the title bar) and links to the website, source code, changelog and licenses; “Check for updates” compares it with the latest GitHub release.
- **In-app updates (since 1.17.0)** — the app checks GitHub Releases at startup. Use “… → Download updates automatically” to enable background downloads. For x64 and ARM64 ZIP builds, the app verifies the archive’s SHA-256 and applies the update when you select “Install and restart”.

**adb**
- Finds `adb.exe` in `PATH`, `ANDROID_HOME`, the Android SDK; otherwise downloads the official platform-tools from Google (with SHA-256-verified mirrors as a fallback).

## Requirements

- Windows 10 1809 or later, x64 or ARM64.
- Developer options and USB debugging (or network / wireless debugging) enabled on the device.
- To build from source — [.NET SDK 10](https://dotnet.microsoft.com/download): `git clone https://github.com/beliy26/AdbManager.git`, `cd AdbManager`, `dotnet run --project src/AdbManager` (or open `AdbManager.sln` in an IDE). Sources are in `src/AdbManager`, the website and screenshots in `docs`, helper scripts in `tools`.

## How it works

App names and icons live inside the APK, and downloading whole APKs is slow. ADB Manager reads only the ZIP central
directory, `AndroidManifest.xml`, `resources.arsc` and the icon file straight from the device (`stat`, `tail`, `dd`),
parses the binary XML and resource table, and supports raster, adaptive and vector icons and split APKs — usually 3–6 adb
calls per app. Results are cached in `%LOCALAPPDATA%\AdbManager\icons`. More details — in the [Russian README](README.md#как-это-работает).

## Credits and license

[MIT](LICENSE). Package databases from [ChistyTV](https://github.com/by-sonic/chistytv) and
[CleanYourTV](https://github.com/Gathin23/cleanyourtv) (both MIT); see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Launchers are not bundled — they are downloaded from their authors' GitHub releases on request.
TV keyboard installation and APK certificate checks are based on ChistyTV. [LeanKey (LeanKeyboard)](https://github.com/yuliskov/LeanKeyboard) (MIT) is downloaded from its author's GitHub releases on request. [Gboard](https://play.google.com/store/apps/details?id=com.google.android.inputmethod.latin) is provided by Google and installed from an APK selected by the user.
