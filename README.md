# Software License Inventory

A SkyCD plugin that imports, lists, and exports software license and subscription
records. It keeps the inventory in a local `accounts.json` file.

Install **Software License Inventory** from the SkyCD Marketplace. Use `sync`
with a JSON file and a provider ID of your choice. Each record includes a
`product` and may include `seats`, `expiresUtc`, `renewsUtc`, or `notes`.
A record with `renewsUtc` or `"kind": "subscription"` is a subscription.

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
