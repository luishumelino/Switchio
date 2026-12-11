namespace Switchio.Core.Services;

/// <summary>
/// Manages launching Switchio automatically when the user signs in to Windows.
/// </summary>
public interface IStartupService
{
    bool IsEnabled();

    void SetEnabled(bool enabled);
}
