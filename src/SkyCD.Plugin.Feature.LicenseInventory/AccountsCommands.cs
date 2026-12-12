using System;
using System.Threading.Tasks;
using CommandDotNet;
using SkyCD.SDK.Capabilities.Cli;
using SkyCD.SDK.Localization;
using SkyCD.Plugin.Feature.LicenseInventory.Import;

namespace SkyCD.Plugin.Feature.LicenseInventory;

[Command("sync", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.sync")]
public sealed class AccountsSyncCommand(ITranslationProvider? translations = null) : ICliPluginCapability, ISupportsJsonOutput
{
    public bool JsonOutput { get; set; }

    [DefaultCommand]
    public async Task<int> Execute(
        string providerId,
        [Option("from")] string? fromFile = null,
        [Option("store")] string? storePath = null)
    {
        if (string.IsNullOrWhiteSpace(fromFile))
        {
            await Console.Error.WriteLineAsync(LicenseInventoryTranslations.Format(translations, "errors.import_file_required", "Specify a JSON import file with --from."));
            return 2;
        }

        return await AccountsCliOperations.SyncAsync(
            providerId, fromFile, storePath, JsonOutput, Console.Out, Console.Error, translations);
    }
}

/// <summary>
/// Plugin-defined <c>list</c> commands: <c>list licenses</c> and <c>list subscriptions</c>.
/// </summary>
[Command("list", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.list")]
public sealed class AccountsListCommand(ITranslationProvider? translations = null) : ICliPluginCapability, ISupportsJsonOutput
{
    [Subcommand] public LicensesListCommand Licenses { get; } = new(translations);
    [Subcommand] public SubscriptionsListCommand Subscriptions { get; } = new(translations);

    public bool JsonOutput { get; set; }
}

/// <summary>
/// Lists license records in human or JSON form.
/// </summary>
[Command("licenses", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.licenses")]
public sealed class LicensesListCommand(ITranslationProvider? translations = null) : ICliPluginCapability, ISupportsJsonOutput
{
    public bool JsonOutput { get; set; }

    [DefaultCommand]
    public Task<int> Execute([Option("store")] string? storePath = null)
    {
        return AccountsCliOperations.ListAsync("licenses", storePath, JsonOutput, Console.Out, Console.Error, translations);
    }
}

/// <summary>
/// Lists subscription records in human or JSON form.
/// </summary>
[Command("subscriptions", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.subscriptions")]
public sealed class SubscriptionsListCommand(ITranslationProvider? translations = null) : ICliPluginCapability, ISupportsJsonOutput
{
    public bool JsonOutput { get; set; }

    [DefaultCommand]
    public Task<int> Execute([Option("store")] string? storePath = null)
    {
        return AccountsCliOperations.ListAsync("subscriptions", storePath, JsonOutput, Console.Out, Console.Error, translations);
    }
}

/// <summary>
/// Plugin-defined <c>export</c> commands: <c>export inventory</c>.
/// </summary>
[Command("export", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.export")]
public sealed class AccountsExportCommand(ITranslationProvider? translations = null) : ICliPluginCapability
{
    [Subcommand] public InventoryExportCommand Inventory { get; } = new(translations);
}

/// <summary>
/// Exports the full ownership inventory as JSON to standard output or a file.
/// </summary>
[Command("inventory", Description = LicenseInventoryTranslations.CatalogNamespace + ".message.cli_help.inventory")]
public sealed class InventoryExportCommand(ITranslationProvider? translations = null) : ICliPluginCapability
{
    [DefaultCommand]
    public Task<int> Execute(
        [Option("store")] string? storePath = null,
        [Option("out")] string? outFile = null)
    {
        return AccountsCliOperations.ExportInventoryAsync(storePath, outFile, Console.Out, Console.Error, translations);
    }
}
