using System;
using System.Globalization;
using SkyCD.Plugin.Feature.LicenseInventory.Exceptions;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Feature.LicenseInventory;

public sealed class LicenseInventoryTranslations : IPluginCapability
{
    internal const string CatalogNamespace = "plugins.feature.licenseinventory";

    private const string ExceptionPrefix = "exceptions.sky_cd.plugin.feature.license_inventory.exceptions.";

    public LicenseInventoryTranslations(ITranslationRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(LicenseInventoryTranslations).Assembly,
            "SkyCD.Plugin.Feature.LicenseInventory.Translations."));
    }

    internal static string DescribeImportFailure(ITranslationProvider? translations, Exception exception) => exception switch
    {
        LicenseImportNegativeSeatsException seats => TranslateException(translations,
            "license_import_negative_seats_exception", seats, seats.Product),
        LicenseImportArrayRequiredException => TranslateException(translations,
            "license_import_array_required_exception", exception),
        LicenseImportProductRequiredException => TranslateException(translations,
            "license_import_product_required_exception", exception),
        _ => exception.Message
    };

    private static string TranslateException(ITranslationProvider? translations, string key, Exception exception,
        params object[] arguments)
    {
        var fullKey = ExceptionPrefix + key;
        var translated = translations?.Format(fullKey, arguments);
        return translated is null || translated == fullKey ? exception.Message : translated;
    }

    internal static string Format(ITranslationProvider? translations, string key, string fallback,
        params object[] arguments)
    {
        var translated = translations?.Format(key, arguments);
        return translated is null || translated == key
            ? string.Format(CultureInfo.InvariantCulture, fallback, arguments)
            : translated;
    }
}
