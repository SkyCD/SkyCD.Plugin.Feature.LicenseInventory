using System;
using System.Threading.Tasks;
using CommandDotNet;
using SkyCD.SDK.Capabilities.Cli;
using SkyCD.Plugin.Feature.LicenseInventory.Import;

namespace SkyCD.Plugin.Feature.LicenseInventory;

[Command("sync", Description = "Import licenses and subscriptions from a JSON file.")]
public sealed class AccountsSyncCommand : ICliPluginCapability, ISupportsJsonOutput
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
            await Console.Error.WriteLineAsync("Specify a JSON import file with --from.");
            return 2;
        }

        return await AccountsCliOperations.SyncAsync(
            providerId, fromFile, storePath, JsonOutput, Console.Out, Console.Error);
    }
}

/// <summary>
/// Plugin-defined <c>list</c> commands: <c>list licenses</c> and <c>list subscriptions</c>.
/// </summary>
[Command("list", Description = "Browse the commands for listing saved licenses and subscriptions.")]
public sealed class AccountsListCommand : ICliPluginCapability, ISupportsJsonOutput
{
    [Subcommand] public LicensesListCommand Licenses { get; } = new();
    [Subcommand] public SubscriptionsListCommand Subscriptions { get; } = new();

    public bool JsonOutput { get; set; }
}

/// <summary>
/// Lists license records in human or JSON form.
/// </summary>
[Command("licenses", Description = "List software licenses saved in the account inventory.")]
public sealed class LicensesListCommand : ICliPluginCapability, ISupportsJsonOutput
{
    public bool JsonOutput { get; set; }

    [DefaultCommand]
    public Task<int> Execute([Option("store")] string? storePath = null)
    {
        return AccountsCliOperations.ListAsync("licenses", storePath, JsonOutput, Console.Out, Console.Error);
    }
}

/// <summary>
/// Lists subscription records in human or JSON form.
/// </summary>
[Command("subscriptions", Description = "List subscriptions saved in the account inventory.")]
public sealed class SubscriptionsListCommand : ICliPluginCapability, ISupportsJsonOutput
{
    public bool JsonOutput { get; set; }

    [DefaultCommand]
    public Task<int> Execute([Option("store")] string? storePath = null)
    {
        return AccountsCliOperations.ListAsync("subscriptions", storePath, JsonOutput, Console.Out, Console.Error);
    }
}

/// <summary>
/// Plugin-defined <c>export</c> commands: <c>export inventory</c>.
/// </summary>
[Command("export", Description = "Browse the commands for exporting account inventory data.")]
public sealed class AccountsExportCommand : ICliPluginCapability
{
    [Subcommand] public InventoryExportCommand Inventory { get; } = new();
}

/// <summary>
/// Exports the full ownership inventory as JSON to standard output or a file.
/// </summary>
[Command("inventory", Description = "Export the full account inventory as JSON to the console or a file.")]
public sealed class InventoryExportCommand : ICliPluginCapability
{
    [DefaultCommand]
    public Task<int> Execute(
        [Option("store")] string? storePath = null,
        [Option("out")] string? outFile = null)
    {
        return AccountsCliOperations.ExportInventoryAsync(storePath, outFile, Console.Out, Console.Error);
    }
}
