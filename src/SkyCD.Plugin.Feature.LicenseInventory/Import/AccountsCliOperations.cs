using SkyCD.Plugin.Feature.LicenseInventory.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using SkyCD.SDK.Localization;
using SkyCD.Plugin.Feature.LicenseInventory.Models;

namespace SkyCD.Plugin.Feature.LicenseInventory.Import;

/// <summary>
/// Shared, host-independent implementation behind the account CLI commands.
/// </summary>
public static class AccountsCliOperations
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly JsonSerializerOptions ImportOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string ResolveStorePath(string? storePath) =>
        string.IsNullOrWhiteSpace(storePath) ? AccountStore.DefaultPath() : storePath;

    /// <summary>
    /// Imports and normalizes inventory records for the specified provider.
    /// </summary>
    public static async Task<int> SyncAsync(
        string providerId,
        string fromFile,
        string? storePath,
        bool jsonOutput,
        TextWriter stdout,
        TextWriter stderr,
        ITranslationProvider? translations = null)
    {
        var store = new AccountStore(ResolveStorePath(storePath));
        AccountData data;
        try
        {
            data = store.Load();
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.store_load_failed",
                "Cannot load account store: {0}", exception.Message));
            return 3;
        }

        if (!File.Exists(fromFile))
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.import_file_missing",
                "Import file not found: {0}", fromFile));
            return 2;
        }

        List<ImportedAccountRow> imported;
        try
        {
            imported = await ReadImportFileAsync(fromFile);
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.import_failed",
                "Cannot import '{0}': {1}", fromFile, LicenseInventoryTranslations.DescribeImportFailure(translations, exception)));
            return 2;
        }

        var licenses = imported.Where(row => !row.IsSubscription).Select(row => new LicenseRecord
        {
            Id = MakeId(providerId, "license", row.Product!),
            Provider = providerId,
            Product = row.Product!.Trim(),
            Seats = row.Seats,
            ExpiresUtc = row.ExpiresUtc,
            Notes = string.IsNullOrWhiteSpace(row.Notes) ? null : row.Notes.Trim()
        });
        var subscriptions = imported.Where(row => row.IsSubscription).Select(row => new SubscriptionRecord
        {
            Id = MakeId(providerId, "subscription", row.Product!),
            Provider = providerId,
            Product = row.Product!.Trim(),
            Seats = row.Seats,
            RenewsUtc = row.RenewsUtc,
            Notes = string.IsNullOrWhiteSpace(row.Notes) ? null : row.Notes.Trim()
        });
        var (added, updated) = store.Upsert(data, licenses, subscriptions);
        data.LastSyncedUtcByProvider[providerId] = DateTimeOffset.UtcNow.ToString("o");

        try
        {
            store.Save(data);
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.store_save_failed",
                "Cannot save account store: {0}", exception.Message));
            return 3;
        }

        if (jsonOutput)
        {
            await stdout.WriteLineAsync(JsonSerializer.Serialize(new
            {
                command = $"sync {providerId}",
                provider = providerId,
                added,
                updated,
                licenses = data.Licenses.Count,
                subscriptions = data.Subscriptions.Count,
                store = storePath ?? AccountStore.DefaultPath(),
                lastSyncedUtc = data.LastSyncedUtcByProvider[providerId]
            }, JsonOptions));
        }
        else
        {
            await stdout.WriteLineAsync(
                LicenseInventoryTranslations.Format(translations, "message.cli_inventory.sync_complete",
                    "Synced {0}: {1} added, {2} updated ({3} licenses, {4} subscriptions).",
                    providerId, added, updated, data.Licenses.Count, data.Subscriptions.Count));
        }

        return 0;
    }

    /// <summary>
    /// Lists licenses or subscriptions in human or JSON form.
    /// </summary>
    public static async Task<int> ListAsync(
        string kind,
        string? storePath,
        bool jsonOutput,
        TextWriter stdout,
        TextWriter stderr,
        ITranslationProvider? translations = null)
    {
        AccountData data;
        try
        {
            data = new AccountStore(ResolveStorePath(storePath)).Load();
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.store_load_failed",
                "Cannot load account store: {0}", exception.Message));
            return 3;
        }

        var now = DateTimeOffset.UtcNow;
        if (jsonOutput)
        {
            object payload = kind == "subscriptions"
                ? new { subscriptions = data.Subscriptions.Select(s => SubscriptionView(s, now)).ToArray() }
                : new { licenses = data.Licenses.Select(l => LicenseView(l, now)).ToArray() };
            await stdout.WriteLineAsync(JsonSerializer.Serialize(payload, JsonOptions));
            return 0;
        }

        if (kind == "subscriptions")
        {
            if (data.Subscriptions.Count == 0)
            {
                await stdout.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "message.cli_inventory.no_subscriptions",
                    "No subscriptions recorded."));
                return 0;
            }

            await stdout.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "message.cli_inventory.subscription_columns",
                    "ID | PROVIDER | PRODUCT | SEATS | RENEWS | STATUS"));
            foreach (var subscription in data.Subscriptions)
            {
                await stdout.WriteLineAsync(
                    $"{subscription.Id} | {subscription.Provider} | {subscription.Product} | " +
                    $"{subscription.Seats} | {FormatDate(subscription.RenewsUtc)} | {FormatStatus(translations, subscription.EvaluateStatus(now))}");
            }

            return 0;
        }

        if (data.Licenses.Count == 0)
        {
            await stdout.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "message.cli_inventory.no_licenses",
                "No licenses recorded."));
            return 0;
        }

        await stdout.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "message.cli_inventory.license_columns",
                "ID | PROVIDER | PRODUCT | SEATS | EXPIRES | STATUS"));
        foreach (var license in data.Licenses)
        {
            await stdout.WriteLineAsync(
                $"{license.Id} | {license.Provider} | {license.Product} | " +
                $"{license.Seats} | {FormatDate(license.ExpiresUtc)} | {FormatStatus(translations, license.EvaluateStatus(now))}");
        }

        return 0;
    }

    /// <summary>
    /// Exports the full inventory as JSON to standard output or a file.
    /// </summary>
    public static async Task<int> ExportInventoryAsync(
        string? storePath,
        string? outFile,
        TextWriter stdout,
        TextWriter stderr,
        ITranslationProvider? translations = null)
    {
        AccountData data;
        try
        {
            data = new AccountStore(ResolveStorePath(storePath)).Load();
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.store_load_failed",
                "Cannot load account store: {0}", exception.Message));
            return 3;
        }

        var now = DateTimeOffset.UtcNow;
        var payload = new
        {
            version = 1,
            exportedAtUtc = now,
            licenses = data.Licenses.Select(l => LicenseView(l, now)).ToArray(),
            subscriptions = data.Subscriptions.Select(s => SubscriptionView(s, now)).ToArray()
        };
        var json = JsonSerializer.Serialize(payload, JsonOptions);

        if (string.IsNullOrWhiteSpace(outFile))
        {
            await stdout.WriteLineAsync(json);
            return 0;
        }

        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(outFile));
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(outFile, json);
        }
        catch (Exception exception)
        {
            await stderr.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.export_write_failed",
                "Cannot write '{0}': {1}", outFile, exception.Message));
            return 3;
        }

        await stdout.WriteLineAsync(
            LicenseInventoryTranslations.Format(translations, "message.cli_inventory.export_complete",
                "Wrote inventory to {0} ({1} licenses, {2} subscriptions).",
                outFile, data.Licenses.Count, data.Subscriptions.Count));
        return 0;
    }

    private static object LicenseView(LicenseRecord license, DateTimeOffset now) => new
    {
        id = license.Id,
        provider = license.Provider,
        product = license.Product,
        seats = license.Seats,
        expiresUtc = license.ExpiresUtc,
        status = license.EvaluateStatus(now),
        notes = license.Notes
    };

    private static object SubscriptionView(SubscriptionRecord subscription, DateTimeOffset now) => new
    {
        id = subscription.Id,
        provider = subscription.Provider,
        product = subscription.Product,
        seats = subscription.Seats,
        renewsUtc = subscription.RenewsUtc,
        status = subscription.EvaluateStatus(now),
        notes = subscription.Notes
    };

    private static string FormatStatus(ITranslationProvider? translations, string status) =>
        LicenseInventoryTranslations.Format(translations, "message.cli_inventory.status." + status.Replace('-', '_'), status);

    private static string FormatDate(DateTimeOffset? value) =>
        value?.ToString("yyyy-MM-dd") ?? "-";

    private static string MakeId(string providerId, string kind, string product)
    {
        var normalized = new string(product.Trim().ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : '-').ToArray());
        var slug = string.Join("-", normalized.Split('-', StringSplitOptions.RemoveEmptyEntries));
        return $"{providerId}:{kind}:{(slug.Length == 0 ? "unnamed" : slug)}";
    }

    private static async Task<List<ImportedAccountRow>> ReadImportFileAsync(string path)
    {
        var json = await File.ReadAllTextAsync(path);
        var rows = JsonSerializer.Deserialize<List<ImportedAccountRow>>(json, ImportOptions)
            ?? throw new LicenseImportArrayRequiredException();

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row?.Product))
            {
                throw new LicenseImportProductRequiredException();
            }

            if (row.Seats < 0)
            {
                throw new LicenseImportNegativeSeatsException(row.Product);
            }
        }

        return rows;
    }
}
