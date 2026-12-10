# Software License Inventory

A SkyCD plugin that imports, lists, and exports software license and subscription
records. It keeps the inventory in a local `accounts.json` file.

Install **Software License Inventory** from the SkyCD Marketplace. To import
records with `sync`, also install and enable a provider implementing the
`IAccountSyncProvider` capability.

```sh
skycd sync <provider-id> --from records.json
skycd list licenses
skycd list subscriptions
skycd export inventory --out inventory.json
```

All commands accept `--store <path>` to select the inventory file. `sync` and
`list` support the global `--json` flag. `export inventory` always writes JSON.

In the desktop app, choose **Tools → Collect licenses from catalog** to add
products from the open catalog to the same inventory. It reads product records
that publish `AccountRecordId`, `AccountProvider`, and `AccountProduct` properties.
Existing seat counts, expiration dates, and notes are retained.

To build and test with .NET 10, run `dotnet test`. The plugin and package use the
MIT license. The distribution includes the original SkyCD license notice.
