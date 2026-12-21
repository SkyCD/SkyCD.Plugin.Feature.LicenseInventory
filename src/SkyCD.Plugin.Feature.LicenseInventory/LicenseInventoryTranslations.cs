using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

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
