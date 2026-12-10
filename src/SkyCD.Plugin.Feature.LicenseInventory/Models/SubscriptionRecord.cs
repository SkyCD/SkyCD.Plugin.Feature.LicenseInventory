using System;

namespace SkyCD.Plugin.Feature.LicenseInventory.Models;

public sealed record SubscriptionRecord
{
    public required string Id { get; init; }
    public required string Provider { get; init; }
    public required string Product { get; init; }
    public int Seats { get; init; } = 1;
    public DateTimeOffset? RenewsUtc { get; init; }
    public string? Notes { get; init; }

    public string EvaluateStatus(DateTimeOffset asOf)
    {
        if (RenewsUtc is null)
        {
            return "no-renewal";
        }

        if (asOf > RenewsUtc.Value)
        {
            return "expired";
        }

        return (RenewsUtc.Value - asOf) <= TimeSpan.FromDays(30) ? "expiring" : "active";
    }
}
