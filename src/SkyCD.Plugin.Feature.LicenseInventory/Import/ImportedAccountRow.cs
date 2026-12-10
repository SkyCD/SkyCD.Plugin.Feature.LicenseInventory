using System;

namespace SkyCD.Plugin.Feature.LicenseInventory.Import;

internal sealed record ImportedAccountRow
{
    public string? Product { get; init; }
    public string? Kind { get; init; }
    public int Seats { get; init; } = 1;
    public DateTimeOffset? ExpiresUtc { get; init; }
    public DateTimeOffset? RenewsUtc { get; init; }
    public string? Notes { get; init; }

    internal bool IsSubscription => RenewsUtc is not null ||
        string.Equals(Kind, "subscription", StringComparison.OrdinalIgnoreCase);
}
