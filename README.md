# Switchio

[![CI](https://github.com/luishumelino/Switchio/actions/workflows/ci.yml/badge.svg)](https://github.com/luishumelino/Switchio/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/Platform-Windows%2011-0078D4)
![.NET](https://img.shields.io/badge/.NET-8.0%20LTS-512BD4)

**English** | [Português (Brasil)](README.pt-BR.md)

**Switchio** is a lightweight native Windows 11 desktop utility that lets you switch your default Windows **audio outputs and microphones** instantaneously using **unlimited global keyboard shortcuts (hotkeys)**.

For example, bind `Ctrl + 0` to your headphones, `Ctrl + 1` to your monitor speakers, `Ctrl + Shift + 1` to your desk microphone, `Ctrl + Shift + 2` to your headset mic, or any other combinations for as many playback and capture devices as you have connected.

---

## Features

- **Automatic Output & Microphone Detection**: Automatically discovers all Windows audio playback (`eRender`) and capture/microphone (`eCapture`) endpoints via the Windows Core Audio API (`IMMDeviceEnumerator`) and updates live via `IMMNotificationClient` whenever devices are plugged in, unplugged, enabled, disabled, or switched externally.
- **Unlimited Global Hotkeys**: Assign as many global keyboard shortcuts as you want across both **Output Devices** and **Input Devices** using Win32 `RegisterHotKey`. Bindings persist by Windows Endpoint ID so USB and Bluetooth devices keep their shortcuts across reconnects.
- **Interactive Shortcut Recorder & Conflict Protection**: Click any device's shortcut box and press your key combination directly. Switchio prevents duplicate assignments across outputs and microphones and alerts you if Windows reports a conflict with another program.
- **Windows 11 Fluent Design**: Built with `WPF-UI` using Mica backdrop, rounded corners, and automatic Windows Light/Dark/High-Contrast theme tracking.
- **Discreet OSD Notification**: Optional non-activating bottom-right overlay confirming the newly active audio output or microphone and shortcut without pulling focus from games or full-screen apps.
- **Default Communications Switching**: Optionally updates the Windows Default Communications device (`eCommunications`) used by Discord, Microsoft Teams, and voice calls at the same time.
- **System Tray Integration**: Quick-switch active audio outputs and microphones, pause/resume hotkeys, open the main window, or exit directly from the tray menu.
- **Single-Instance Protection**: Launching Switchio while it is already running brings the existing window to the foreground.
- **Bilingual UI (EN / PT-BR)**: Live-switchable between English, Português (Brasil), or automatic Windows language detection.

---

## Requirements

- **Operating System**: Windows 11 (64-bit)
- **Runtime / SDK (only if building from source)**: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## Usage

1. Launch **Switchio**. Connected active devices appear automatically under the **Output Devices** and **Input Devices** tabs.
2. Click the shortcut box next to any output or microphone (e.g., **Click to record shortcut**) and press your desired combination such as `Ctrl + 0` or `Ctrl + Alt + 1`.
   - Press **Esc** to cancel recording.
   - Press **Backspace** / **Delete** or click the **×** icon to remove an assigned shortcut.
3. Press your shortcut anywhere in Windows — even when minimized to the system tray or inside a game — to switch the default output or microphone immediately.
4. Click **Set as default** or use the system tray icon menu to switch outputs and microphones manually with a single click.

---

## Settings

All changes in the **Settings** tab are saved automatically to `%APPDATA%\Switchio\settings.json`:

| Setting | Description | Default |
| --- | --- | --- |
| **Start automatically with Windows** | Adds/removes Switchio from `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin rights required). | Off |
| **Start minimized** | Launches silently in the system tray while keeping global hotkeys active. | Off |
| **When closing the window** | Choose between **Minimize to system tray** or **Exit application**. | Minimize to tray |
| **Language** | **Auto (Windows language)**, **Português (Brasil)**, or **English**. | Auto |
| **Disable global hotkeys** | Temporarily suspends all global shortcuts without deleting saved bindings. | Off |
| **Show switch notification** | Displays a discreet bottom-right Windows 11 toast on hotkey switch for outputs and microphones. | On |
| **Also switch Default Communications device** | Updates `eCommunications` alongside `eConsole` and `eMultimedia`. | On |
| **Show disabled devices** | Lists outputs and microphones currently disabled in Windows Sound settings. | Off |
| **Show disconnected devices** | Lists unplugged outputs/microphones and remembered devices with saved shortcuts. | Off |

---

## Architecture

```text
Switchio/
├── .github/
│   ├── ISSUE_TEMPLATE/         # Bug report & feature request templates
│   └── workflows/              # CI build/test & Windows release workflows
├── src/
│   ├── Switchio.Core/          # Platform-agnostic domain models, JSON store, filters, localization, coordinator
│   ├── Switchio.Windows/       # Core Audio COM, IPolicyConfig, Win32 hotkeys, HKCU startup, single-instance guard
│   └── Switchio.App/           # Windows 11 WPF UI (WPF-UI Fluent + CommunityToolkit.Mvvm) & System Tray
├── tests/
│   └── Switchio.Core.Tests/    # xUnit unit tests for domain logic, hotkeys, filtering, persistence, localization
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE
└── Switchio.sln
```

---

## Building from Source

On **Windows 11** with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installed:

```powershell
# Restore and build the full solution
dotnet restore Switchio.sln
dotnet build Switchio.sln --configuration Release

# Run the WPF app
dotnet run --project src/Switchio.App/Switchio.App.csproj --configuration Release

# Run unit tests
dotnet test tests/Switchio.Core.Tests/Switchio.Core.Tests.csproj --configuration Release
```

### Publishing a Single-File Portable Executable

```powershell
dotnet publish src/Switchio.App/Switchio.App.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish/win-x64
```

This produces `publish/win-x64/Switchio.exe`, which runs standalone on Windows 11 without requiring a preinstalled .NET runtime.

---

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and our [Code of Conduct](CODE_OF_CONDUCT.md) before opening a pull request.

## License

Licensed under the [MIT License](LICENSE).