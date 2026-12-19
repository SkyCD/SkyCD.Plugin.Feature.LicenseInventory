using SkyCD.SDK.Properties;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Models;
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
            [KnownPropertyKeys.Title] = JsonSerializer.SerializeToElement("Example"),
            ["Serial number"] = "serial-must-not-be-copied"
        };
        var catalog = new TestCatalog([
            new CatalogItem("account", "MAGIX", CatalogItemKind.Folder) { SourceType = "magix.account" },
            new CatalogItem("product", "Example.exe", CatalogItemKind.File) { ParentId = "account", Properties = new SkyCD.SDK.Properties.PropertiesCollection(properties) },
            new CatalogItem("duplicate", "Another copy.exe", CatalogItemKind.File) { ParentId = "account", Properties = new SkyCD.SDK.Properties.PropertiesCollection(properties) },
            new CatalogItem("asset", "Manual.pdf", CatalogItemKind.File)
            {
                ParentId = "account"
            }
        ]);

        Assert.Equal(1, await CatalogLicenseReader.CollectAsync(catalog, store));
        var license = Assert.Single(store.Load().Licenses);
        Assert.Equal("Example", license.Product);
        Assert.Equal(3, license.Seats);
        Assert.Equal("Shared license", license.Notes);
        Assert.DoesNotContain("serial-must-not-be-copied", System.IO.File.ReadAllText(workspace.GetPath("accounts.json")));
    }

    private sealed class TestCatalog(CatalogItem[] records) : ICatalogCollection, ICatalog, ICatalogItemsCollection
    {
        public string Id => "test";
        public ICatalog Active => this;
        public ICatalog CreateTemporary() => throw new NotSupportedException();
        public ICatalogItemsCollection Items => this;
        public SkyCD.SDK.Properties.PropertiesCollection Properties { get; } = new();
        public Task SaveAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        ICatalog? ICatalogQueryableCollection<ICatalog>.FindById(string id) => id == Id ? this : null;
        Type IQueryable.ElementType => typeof(CatalogItem);
        System.Linq.Expressions.Expression IQueryable.Expression => QueryDocuments().Expression;
        IQueryProvider IQueryable.Provider => QueryDocuments().Provider;
        IEnumerator<ICatalog> IEnumerable<ICatalog>.GetEnumerator() => ((IEnumerable<ICatalog>)new ICatalog[] { this }).GetEnumerator();
        IEnumerator<CatalogItem> IEnumerable<CatalogItem>.GetEnumerator() => QueryDocuments().GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => QueryDocuments().GetEnumerator();
        public void Dispose() { }

        public string? OpenedCatalogPath => null;

        public Task<CatalogItem?> GetDocumentAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(records.SingleOrDefault(record => record.Id == id));

        public IQueryable<CatalogItem> QueryDocuments() => records.AsQueryable();

        public IAsyncEnumerable<CatalogItem> GetAll(CancellationToken cancellationToken = default) =>
            records.ToAsyncEnumerable();

        public Task ReplaceAsync(IAsyncEnumerable<CatalogItem> documents,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task UpsertAsync(ICatalogMediaToken token, CatalogItem record,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteAsync(ICatalogMediaToken token, string sourceRecordId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
