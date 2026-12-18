using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.LicenseInventory.Import;
using SkyCD.Plugin.Feature.LicenseInventory.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Services;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Feature.LicenseInventory.Tests;

public sealed class CatalogLicenseReaderTests
{
    [Fact]
    public async Task CollectsCanonicalProductRecordsAndPreservesSavedLicenseAttributes()
    {
        using var workspace = new TestWorkspace();
        var store = new AccountStore(workspace.GetPath("accounts.json"));
        var data = new AccountData();
        data.Licenses.Add(new LicenseRecord
        {
            Id = "magix:license:example",
            Product = "Old name",
            Provider = "magix",
            Seats = 3,
            Notes = "Shared license"
        });
        store.Save(data);

        var properties = new Dictionary<string, object?>
        {
            [KnownPropertyKeys.LiveSourceRecordId] = "/account/magix:license:example",
            [KnownPropertyKeys.Title] = JsonSerializer.SerializeToElement("Example"),
            ["Serial number"] = "serial-must-not-be-copied"
        };
        var catalog = new TestCatalog([
            new CatalogRecord("account", "MAGIX", CatalogRecordKind.Folder) { SourceType = "magix.account" },
            new CatalogRecord("product", "Example.exe", CatalogRecordKind.File) { ParentId = "account", Properties = properties },
            new CatalogRecord("duplicate", "Another copy.exe", CatalogRecordKind.File) { ParentId = "account", Properties = properties },
            new CatalogRecord("asset", "Manual.pdf", CatalogRecordKind.File)
            {
                ParentId = "account",
                Properties = new Dictionary<string, object?>
                {
                    [KnownPropertyKeys.LiveSourceRecordId] = "/account/magix:license:example-manual"
                }
            }
        ]);

        Assert.Equal(1, await CatalogLicenseReader.CollectAsync(catalog, store));
        var license = Assert.Single(store.Load().Licenses);
        Assert.Equal("Example", license.Product);
        Assert.Equal(3, license.Seats);
        Assert.Equal("Shared license", license.Notes);
        Assert.DoesNotContain("serial-must-not-be-copied", System.IO.File.ReadAllText(workspace.GetPath("accounts.json")));
    }

    private sealed class TestCatalog(CatalogRecord[] records) : ICatalogService, ICatalogRepository
    {
        public string Id => "test";
        public ICatalogRepository GetCatalogRepository(string? catalogId = null) => this;
        public ICatalogRepository CreateTemporaryCatalogRepository() => throw new NotSupportedException();
        public void Dispose() { }

        public string? OpenedCatalogPath => null;

        public Task<CatalogRecord?> GetDocumentAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(records.SingleOrDefault(record => record.Id == id));

        public IQueryable<CatalogRecord> QueryDocuments() => records.AsQueryable();

        public IAsyncEnumerable<CatalogRecord> ReadDocumentsAsync(CancellationToken cancellationToken = default) =>
            records.ToAsyncEnumerable();

        public Task ReplaceDocumentsAsync(IAsyncEnumerable<CatalogRecord> documents,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task UpsertAsync(ICatalogMediaToken token, CatalogRecord record,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteAsync(ICatalogMediaToken token, string sourceRecordId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
