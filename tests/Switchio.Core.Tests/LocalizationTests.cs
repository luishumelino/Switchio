using System.Globalization;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void Catalog_EnglishAndPortugueseBrazil_HaveExactKeyParityAndNonEmptyValues()
    {
        IReadOnlyDictionary<string, string> en = LocalizationCatalog.GetStrings(LocalizationCatalog.EnglishCulture);
        IReadOnlyDictionary<string, string> ptBr = LocalizationCatalog.GetStrings(LocalizationCatalog.PortugueseBrazilCulture);

        Assert.Equal(en.Keys.OrderBy(k => k), ptBr.Keys.OrderBy(k => k));

        foreach (string key in LocalizationCatalog.AllKeys)
        {
            Assert.False(string.IsNullOrWhiteSpace(en[key]), $"Missing English text for {key}");
            Assert.False(string.IsNullOrWhiteSpace(ptBr[key]), $"Missing Portuguese text for {key}");
        }
    }

    [Fact]
    public void ResolveCultureCode_HandlesAutoAndExplicitLanguages()
    {
        Assert.Equal(
            LocalizationCatalog.PortugueseBrazilCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.Auto, CultureInfo.GetCultureInfo("pt-BR")));

        Assert.Equal(
            LocalizationCatalog.PortugueseBrazilCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.Auto, CultureInfo.GetCultureInfo("pt-PT")));

        Assert.Equal(
            LocalizationCatalog.EnglishCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.Auto, CultureInfo.GetCultureInfo("en-US")));

        Assert.Equal(
            LocalizationCatalog.EnglishCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.Auto, CultureInfo.GetCultureInfo("fr-FR")));

        Assert.Equal(
            LocalizationCatalog.PortugueseBrazilCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.PortugueseBrazil, CultureInfo.GetCultureInfo("en-US")));

        Assert.Equal(
            LocalizationCatalog.EnglishCulture,
            LocalizationCatalog.ResolveCultureCode(AppLanguage.English, CultureInfo.GetCultureInfo("pt-BR")));
    }

    [Fact]
    public void SetLanguage_RaisesIndexerPropertyChangedAndLanguageChangedEvents()
    {
        LocalizationService service = new(AppLanguage.English);
        List<string?> changedProps = [];
        int languageChangedCount = 0;

        service.PropertyChanged += (_, args) => changedProps.Add(args.PropertyName);
        service.LanguageChanged += (_, _) => languageChangedCount++;

        Assert.Equal("Settings", service["Nav.Settings"]);

        service.SetLanguage(AppLanguage.PortugueseBrazil);

        Assert.Equal("Configurações", service["Nav.Settings"]);
        Assert.Contains("Item[]", changedProps);
        Assert.Equal(1, languageChangedCount);
    }
}
