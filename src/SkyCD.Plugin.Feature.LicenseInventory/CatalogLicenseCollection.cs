using System.Collections.Generic;
using SkyCD.SDK.Collections;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Import;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.SDK.Capabilities.Menu;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.LicenseInventory;

public sealed class CatalogLicenseCollection(ICatalogCollection catalog) : IMenuPluginCapability
{
    private const string CollectCommand = "license_inventory.collect_catalog_licenses";

    public IReadOnlyCollection<MenuContribution> GetMenuContributions() =>
        [new(CollectCommand, "Collect licenses from catalog", "Tools")];

    public async Task ExecuteMenuCommandAsync(string commandId, MenuCommandContext context,
        CancellationToken cancellationToken = default)
    {
        if (commandId != CollectCommand)
        {
            return;
        }

        var count = await CatalogLicenseReader.CollectAsync(catalog, new AccountStore(AccountStore.DefaultPath()),
            cancellationToken);
        if (context.HostApi is { } host)
        {
            await host.NotifyAsync(count == 0 ? "No license records found in the catalog."
                : $"Collected {count} license records from the catalog.", cancellationToken);
        }
    }
}
