using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.LicenseInventory.Import;

internal static class CatalogLicenseReader
{
    internal static async Task<int> CollectAsync(ICatalogService catalog, AccountStore store,
        CancellationToken cancellationToken = default)
    {
        var products = new Dictionary<string, LicenseRecord>(StringComparer.OrdinalIgnoreCase);
        using var repository = catalog.GetCatalogRepository();
        await foreach (var record in repository.ReadDocumentsAsync(cancellationToken).WithCancellation(cancellationToken))
        {
            var id = ReadText(record.Properties, KnownPropertyKeys.AccountRecordId);
            var provider = ReadText(record.Properties, KnownPropertyKeys.AccountProvider);
            var product = ReadText(record.Properties, KnownPropertyKeys.AccountProduct);
            if (id is null || provider is null || product is null)
            {
                continue;
            }

            products.TryAdd(id, new LicenseRecord { Id = id, Provider = provider, Product = product });
        }

        if (products.Count == 0)
        {
            return 0;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var data = store.Load();
        foreach (var previous in data.Licenses)
        {
            if (products.TryGetValue(previous.Id, out var product))
            {
                products[previous.Id] = previous with { Provider = product.Provider, Product = product.Product };
            }
        }

        store.Upsert(data, products.Values, []);
        store.Save(data);
        return products.Count;
    }

    private static string? ReadText(IReadOnlyDictionary<string, object?> properties, string key)
    {
        var value = properties.GetValueOrDefault(key) switch
        {
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
            _ => null
        };
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
