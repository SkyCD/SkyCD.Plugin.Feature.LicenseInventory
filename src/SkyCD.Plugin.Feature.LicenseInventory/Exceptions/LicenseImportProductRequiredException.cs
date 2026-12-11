using System;

namespace SkyCD.Plugin.Feature.LicenseInventory.Exceptions;

public sealed class LicenseImportProductRequiredException()
    : InvalidOperationException("Every imported record must set 'product'.");
