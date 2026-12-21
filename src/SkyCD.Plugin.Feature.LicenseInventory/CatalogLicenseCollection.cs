using SkyCD.SDK.UI;
using System.Linq;
using SkyCD.SDK.Database.Catalog;
using System.Collections.Generic;

using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Import;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.SDK.UI.Menu;


namespace SkyCD.Plugin.Feature.LicenseInventory;

public sealed class CatalogLicenseCollection(IUserInterfaceService? hostApi = null) : IMenuPluginCapability
{
    private const string CollectCommand = "license_inventory.collect_catalog_licenses";

    public IReadOnlyCollection<IPositionedMenuItem> MenuContributions =>
        [new PluginMenuItem(CollectCommand, "Collect licenses from catalog", "Tools") { Run = (catalog, _, token) => CollectAsync(catalog, token) }];

    private async Task CollectAsync(ICatalog catalog, CancellationToken cancellationToken)
    {
        var count = await CatalogLicenseReader.CollectAsync(catalog, new AccountStore(AccountStore.DefaultPath()),
            cancellationToken);
        if (hostApi is { } host)
        {
            await host.NotifyAsync(count == 0 ? "No license records found in the catalog."
                : $"Collected {count} license records from the catalog.", cancellationToken);
        }
    }
}
