using System;

namespace SkyCD.Plugin.Feature.LicenseInventory.Exceptions;

public sealed class LicenseImportArrayRequiredException()
    : InvalidOperationException("Import file must contain a JSON array of records.");
