# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.2.3] - 2026-12-17

### Fixed
- Excluded historical Windows ghost audio devices (`DEVICE_STATE_NOTPRESENT`, such as duplicate NVIDIA/HDMI entries created across driver updates) when **Show disconnected devices** is enabled, displaying only genuinely unplugged endpoints (`DEVICE_STATE_UNPLUGGED`) and remembered devices with saved hotkeys.

## [0.2.2] - 2026-12-11

### Changed
- Adopted more natural, casual UI labels in both Portuguese (**Áudio** / **Microfones**, **Ouvindo em** / **Falando em**) and English (**Audio** / **Microphones**, **Listening on** / **Speaking on**), including sidebar tabs, status card, tray sections, and OSD switch toasts.

## [0.2.1] - 2026-12-11

### Changed
- Refined left sidebar navigation labels into **Output Devices** / **Input Devices** (**Dispositivos de saída** / **Dispositivos de entrada**) with a visual divider before **Settings**.
- Enhanced the bottom sidebar status card with dedicated icons and dividers showing both **Current output** (**Saída atual**) and **Current input device** (**Dispositivo de entrada atual**).

## [0.2.0] - 2026-12-11

### Added
- Full support for **Microphones (Audio Capture / Input devices)** alongside Audio Outputs using the same unlimited global hotkeys, real-time detection, visibility filters, and Windows Core Audio switching.
- Dedicated **Microphones** tab in the left navigation rail and live default microphone indicator in the status card.
- Separate **Audio Outputs** and **Microphones** sections in the System Tray context menu for quick switching.
- Distinct microphone icons and OSD toast titles when switching or failing to switch a microphone via hotkey.
- Backward-compatible settings migration inferring `Capture` flow for existing `{0.0.1.*` endpoint bindings.

## [0.1.0] - 2026-12-11

### Added
- Native Windows 11 desktop application built with .NET 8 and WPF (`WPF-UI` Fluent Design with Mica backdrop and automatic Light/Dark system theme tracking).
- Automatic real-time enumeration and live monitoring of Windows audio playback devices via Core Audio API (`IMMDeviceEnumerator` & `IMMNotificationClient`).
- Instant default audio output switching via `IPolicyConfig`, with configurable option to also update the Default Communications device.
- Unlimited global keyboard shortcut bindings (`RegisterHotKey`) persisted by Windows device ID, including an interactive hotkey recorder and conflict detection.
- Discreet non-activating bottom-right Windows 11 OSD switch notification toast (can be toggled in settings).
- System Tray integration with quick-switch device menu, hotkey pause/resume toggle, open window action, and exit command.
- Single-instance protection that brings the existing window forward on secondary launches.
- Full Settings page supporting:
  - Start automatically with Windows (`HKCU\...\Run`).
  - Start minimized to the system tray.
  - Globally disable/enable hotkeys.
  - Show disabled audio devices.
  - Show disconnected/unplugged audio devices (including remembered devices with saved hotkeys).
  - Configurable close button behavior (minimize to tray or exit application).
  - Switchable UI language: Auto (system), English (`en-US`), and Português (Brasil) (`pt-BR`).
- Atomic JSON configuration persistence in `%APPDATA%\Switchio\settings.json`.
- Unit test suite (`Switchio.Core.Tests`) and GitHub Actions CI & Release workflows.
