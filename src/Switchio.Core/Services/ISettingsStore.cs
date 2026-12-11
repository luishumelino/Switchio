using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Loads and persists application settings.
/// </summary>
public interface ISettingsStore
{
    string FilePath { get; }

    AppSettings Load();

    void Save(AppSettings settings);
}
