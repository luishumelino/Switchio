using System.ComponentModel;
using System.Globalization;
using Switchio.Core.Models;

namespace Switchio.Core.Localization;

/// <summary>
/// Observable localization provider that supports live language switching in XAML and code.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    private IReadOnlyDictionary<string, string> _activeStrings;
    private readonly IReadOnlyDictionary<string, string> _fallbackStrings;

    public LocalizationService(AppLanguage initialLanguage = AppLanguage.Auto, CultureInfo? systemCulture = null)
    {
        _fallbackStrings = LocalizationCatalog.GetStrings(LocalizationCatalog.EnglishCulture);
        CurrentLanguage = initialLanguage;
        ActiveCultureCode = LocalizationCatalog.ResolveCultureCode(initialLanguage, systemCulture);
        _activeStrings = LocalizationCatalog.GetStrings(ActiveCultureCode);
    }

    public AppLanguage CurrentLanguage { get; private set; }

    public string ActiveCultureCode { get; private set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? LanguageChanged;

    public string this[string key]
    {
        get
        {
            if (_activeStrings.TryGetValue(key, out string? value))
            {
                return value;
            }

            if (_fallbackStrings.TryGetValue(key, out string? fallback))
            {
                return fallback;
            }

            return key;
        }
    }

    public string Format(string key, params object[] args)
    {
        string template = this[key];
        return string.Format(CultureInfo.GetCultureInfo(ActiveCultureCode), template, args);
    }

    public void SetLanguage(AppLanguage language, CultureInfo? systemCulture = null)
    {
        string resolvedCulture = LocalizationCatalog.ResolveCultureCode(language, systemCulture);
        bool languageChanged = CurrentLanguage != language;
        bool cultureChanged = !string.Equals(ActiveCultureCode, resolvedCulture, StringComparison.OrdinalIgnoreCase);

        if (!languageChanged && !cultureChanged)
        {
            return;
        }

        CurrentLanguage = language;
        ActiveCultureCode = resolvedCulture;
        _activeStrings = LocalizationCatalog.GetStrings(resolvedCulture);

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActiveCultureCode)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
}
