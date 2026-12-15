using SkyCD.SDK.Services;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Import;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.TestSupport;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.Feature.LicenseInventory.Tests;

public sealed class LocalizedErrorsTests
{
    [Fact]
    public async Task NegativeSeatsDiagnosticKeepsTheProductAndFileNames()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, """[{ "product": "CAD Standard", "seats": -1 }]""");
            using var error = new StringWriter();
            var exitCode = await AccountsCliOperations.SyncAsync("licenses", path, path + ".store", false,
                TextWriter.Null, error, new LithuanianTranslations());

            Assert.Equal(2, exitCode);
            Assert.Equal($"Nepavyko importuoti failo „{path}“: Įraše „CAD Standard“ nurodytas neigiamas vietų skaičius.",
                error.ToString().Trim());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LicenseListTranslatesTableButKeepsJsonStatusStable()
    {
        using var workspace = new TestWorkspace();
        var storePath = Path.Combine(workspace.Root, "inventory.json");
        var data = new AccountData();
        data.Licenses.Add(new LicenseRecord { Id = "cad", Provider = "example", Product = "CAD Standard" });
        new AccountStore(storePath).Save(data);
        using var table = new StringWriter();
        using var json = new StringWriter();
        var translations = new LithuanianTranslations();

        Assert.Equal(0, await AccountsCliOperations.ListAsync("licenses", storePath, false, table,
            TextWriter.Null, translations));
        Assert.Contains("BŪSENA", table.ToString());
        Assert.Contains("CAD Standard | 1 | - | neterminuota", table.ToString());

        Assert.Equal(0, await AccountsCliOperations.ListAsync("licenses", storePath, true, json,
            TextWriter.Null, translations));
        using var document = JsonDocument.Parse(json.ToString());
        Assert.Equal("no-expiry", document.RootElement.GetProperty("licenses")[0].GetProperty("status").GetString());
    }

    [Fact]
    public void CapabilityRegistersEnglishAndLithuanianCatalogs()
    {
        var registry = new RecordingRegistry();
        _ = new LicenseInventoryTranslations(registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        Assert.Equivalent(new[] { "en", "lt" }, catalog.GetSupportedCultures());
        Assert.Contains("license_import_negative_seats_exception:", catalog.GetCatalog("en"));
        Assert.Contains("license_import_negative_seats_exception:", catalog.GetCatalog("lt"));
    }

    private sealed class RecordingRegistry : ITranslationService
    {
        public EmbeddedTranslationCatalog? Catalog { get; private set; }

        public void RegisterCatalog(EmbeddedTranslationCatalog catalog) => Catalog = catalog;

        public System.Collections.Generic.IReadOnlyList<SkyCD.SDK.Capabilities.AutoTranslation.ConfiguredAutomaticTranslator>
            ConfiguredAutomaticTranslators => [];

        public System.Threading.Tasks.Task<string> DoAutomaticTranslatationAsync(string serviceId, string text,
            string? langFrom, string langTo, System.Threading.CancellationToken cancellationToken = default)
            => throw new System.NotSupportedException();
    }

    private sealed class LithuanianTranslations : ITranslationService
    {
        public IReadOnlyDictionary<string, string> GetTranslations() => new Dictionary<string, string>();

        public string Get(string key) => key switch
        {
            "message.cli_inventory.license_columns" => "ID | TEIKĖJAS | PRODUKTAS | VIETOS | GALIOJA IKI | BŪSENA",
            "message.cli_inventory.status.no_expiry" => "neterminuota",
            _ => key
        };

        public string Format(string key, params object[] arguments) => key switch
        {
            "errors.import_failed" =>
                string.Format(CultureInfo.InvariantCulture, "Nepavyko importuoti failo „{0}“: {1}", arguments),
            "exceptions.sky_cd.plugin.feature.license_inventory.exceptions.license_import_negative_seats_exception" =>
                string.Format(CultureInfo.InvariantCulture, "Įraše „{0}“ nurodytas neigiamas vietų skaičius.", arguments),
            _ => key
        };

        public void RegisterCatalog(SkyCD.SDK.Localization.EmbeddedTranslationCatalog catalog) { }

        public System.Collections.Generic.IReadOnlyList<SkyCD.SDK.Capabilities.AutoTranslation.ConfiguredAutomaticTranslator>
            ConfiguredAutomaticTranslators => [];

        public System.Threading.Tasks.Task<string> DoAutomaticTranslatationAsync(string serviceId, string text,
            string? langFrom, string langTo, System.Threading.CancellationToken cancellationToken = default)
            => throw new System.NotSupportedException();
    }
}
