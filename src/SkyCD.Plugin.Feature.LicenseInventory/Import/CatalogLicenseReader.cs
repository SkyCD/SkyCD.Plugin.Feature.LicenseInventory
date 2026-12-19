using SkyCD.SDK.Properties;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.SDK.Services;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.Feature.LicenseInventory.Import;

internal static class CatalogLicenseReader
{
    internal static async Task<int> CollectAsync(ICatalogCollection catalog, AccountStore store,
        CancellationToken cancellationToken = default)
    {
        var products = new Dictionary<string, LicenseRecord>(StringComparer.OrdinalIgnoreCase);
        using var repository = catalog.Active;
        var accountProviders = new Dictionary<string, string?>(StringComparer.Ordinal);
        await foreach (var record in repository.Items.GetAll(cancellationToken).WithCancellation(cancellationToken))
        {
            var product = ReadText(record.Properties, KnownPropertyKeys.Title);
            if (record.Kind != CatalogItemKind.File || record.ParentId is not { } parentId || product is null)
            {
                continue;
            }

            if (!accountProviders.TryGetValue(parentId, out var provider))
            {
                var folder = await repository.Items.FindByIdAsync(parentId, cancellationToken);
                provider = folder is { Kind: CatalogItemKind.Folder, SourceType: { } sourceType } &&
                    sourceType.EndsWith(".account", StringComparison.Ordinal)
                    ? sourceType[..^".account".Length] : null;
                accountProviders.Add(parentId, provider);
            }

            if (provider is null)
            {
                continue;
            }

            var normalized = new string(product.ToLowerInvariant()
                .Select(character => char.IsLetterOrDigit(character) ? character : '-').ToArray());
            var slug = string.Join("-", normalized.Split('-', StringSplitOptions.RemoveEmptyEntries));
            var id = $"{provider}:license:{(slug.Length == 0 ? "unnamed" : slug)}";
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
