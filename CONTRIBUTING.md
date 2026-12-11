# Contributing to Switchio

Thank you for your interest in contributing to **Switchio**!

## Prerequisites

- **OS:** Windows 11 (required to run the WPF application and test Windows Core Audio / Win32 hotkey integration).
  - Note: `Switchio.Core` and `Switchio.Core.Tests` are platform-independent `.NET 8` projects and can be built and tested on Windows, Linux, or macOS.
- **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.x or newer).
- **IDE (optional):** Visual Studio 2022 (with `.NET desktop development` workload), JetBrains Rider, or VS Code with C# Dev Kit.

## Project Structure

```text
Switchio/
├── .github/                  # GitHub templates and CI/CD workflows
├── src/
│   ├── Switchio.Core/        # Platform-agnostic domain models, settings, localization, coordinator
│   ├── Switchio.Windows/     # Windows Core Audio COM, PolicyConfig, Win32 hotkeys, registry startup
│   └── Switchio.App/         # Windows 11 WPF UI (WPF-UI Fluent + MVVM) and System Tray
└── tests/
    └── Switchio.Core.Tests/  # xUnit unit tests for Switchio.Core
```

## Coding Guidelines

1. Follow the formatting and naming rules defined in `.editorconfig`.
2. Keep `Switchio.Core` free of Windows-specific dependencies so domain logic stays testable anywhere.
3. Preserve nullable reference type safety (`<Nullable>enable</Nullable>`) with zero warnings.
4. Keep both `en-US` and `pt-BR` entries synchronized in `LocalizationCatalog` whenever adding or changing UI strings.
5. Do not import `System.Windows.Forms` or `System.Drawing` globally into `Switchio.App` — keep them aliased inside tray-specific services to avoid WPF type collisions.

## Running Tests and Building

```bash
# Restore dependencies
dotnet restore Switchio.sln

# Build core & test suite (any OS)
dotnet test tests/Switchio.Core.Tests/Switchio.Core.Tests.csproj -c Release

# Full Windows build (Windows 11 / Windows CI)
dotnet build Switchio.sln -c Release
```

## Pull Request Process

1. Fork the repository and create a feature branch from `main` (e.g., `feat/my-improvement` or `fix/tray-crash`).
2. Add or update unit tests in `tests/Switchio.Core.Tests` covering your changes.
3. Update `CHANGELOG.md` under `[Unreleased]` if your change affects user-facing behavior.
4. Ensure `dotnet build` and `dotnet test` pass cleanly.
5. Open a Pull Request using the repository PR template.
