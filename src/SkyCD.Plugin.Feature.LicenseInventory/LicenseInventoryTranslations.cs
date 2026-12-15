using SkyCD.SDK.Services;
using System;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Feature.LicenseInventory;

public sealed class LicenseInventoryTranslations : IPluginCapability
{
    internal const string CatalogNamespace = "plugins.feature.licenseinventory";

    public LicenseInventoryTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(LicenseInventoryTranslations).Assembly,
            "SkyCD.Plugin.Feature.LicenseInventory.Translations."));
    }
}
