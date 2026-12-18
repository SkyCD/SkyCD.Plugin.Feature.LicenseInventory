[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Feature.LicenseInventory?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Feature.LicenseInventory?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Software License Inventory

Software License Inventory keeps track of the software you pay for. A license is the right to use a program, and a subscription is a license that renews on a schedule. The plugin stores each product you own with its seat count (how many people may use it) and its expiry or renewal date, then labels every record as active, expiring, expired, or without a date. Records live in one JSON file on your computer: you can import them from a file, list them, export them as JSON, or collect them straight from your SkyCD catalog.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Software License Inventory" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Feature.LicenseInventory.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of `lib/` into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

The plugin adds commands to the SkyCD command line (`skycd`) and one entry to the desktop app's **Tools** menu.

1. Create a JSON file with one entry per product. Only `product` is required; you can also set `seats` (people covered, default 1), `expiresUtc`, `renewsUtc` and `notes`:

    ```json
    [
      { "product": "Accounting suite", "seats": 5, "expiresUtc": "2027-03-31" },
      { "product": "Backup service", "kind": "subscription", "seats": 3, "renewsUtc": "2026-12-31" }
    ]
    ```

2. Import the file with `skycd sync contoso --from records.json`, where `contoso` is a provider ID you choose to label where the records came from. A record counts as a subscription when it sets `renewsUtc` or `"kind": "subscription"`; every other record is stored as a license. Syncing again updates the records it already has instead of duplicating them.

3. Browse what you saved: `skycd list licenses` and `skycd list subscriptions` print one line per record with its ID, provider, product, seat count, expiry or renewal date, and a status (`active`, `expiring` within 30 days, `expired`, `no-expiry` or `no-renewal`).

4. Export everything as JSON with `skycd export inventory --out inventory.json`; without `--out`, the JSON goes to the console.

5. All commands accept `--store <path>` to read or write a different inventory file. By default records are kept in `accounts.json` under your local SkyCD application data folder. `sync` and `list` also accept the global `--json` flag for machine-readable output.

6. In the desktop app, choose **Tools → Collect licenses from catalog** to add products from the open catalog to the same inventory. It reads catalog entries that set the `skycd.account_record_id`, `skycd.account_provider` and `skycd.account_product` properties, keeps any existing seat counts, expiry dates and notes, and reports how many records it collected.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Feature.LicenseInventory/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; the project builds from the published SkyCD packages, so restore requires access to the SkyCD GitHub Packages feed (no SkyCD host checkout needed).
- Build and test: `dotnet build SkyCD.Plugin.Feature.LicenseInventory.slnx -c Release` and `dotnet test SkyCD.Plugin.Feature.LicenseInventory.slnx -c Release --no-build`.

The plugin and its package use the MIT license; see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) for the bundled third-party component notices. The distribution includes the original SkyCD license notice.