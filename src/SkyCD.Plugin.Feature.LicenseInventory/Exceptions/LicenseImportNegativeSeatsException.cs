using System;

namespace SkyCD.Plugin.Feature.LicenseInventory.Exceptions;

public sealed class LicenseImportNegativeSeatsException(string product)
    : InvalidOperationException($"Record '{product}' has negative seats.")
{
    public string Product { get; } = product;
}
