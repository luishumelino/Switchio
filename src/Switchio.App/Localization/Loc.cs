using Switchio.Core.Localization;

namespace Switchio.App.Localization;

/// <summary>
/// Static XAML binding entry point exposing the active <see cref="LocalizationService"/> instance.
/// </summary>
public static class Loc
{
    public static LocalizationService Instance { get; set; } = new();
}
