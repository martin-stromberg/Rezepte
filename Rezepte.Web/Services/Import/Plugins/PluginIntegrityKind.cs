namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Well-known plugin integrity verification outcomes.
/// </summary>
public static class PluginIntegrityKind
{
    /// <summary>
    /// The artifact matched a deployed manifest.
    /// </summary>
    public const string Verified = "Verified";

    /// <summary>
    /// The artifact has no manifest but its computed manifest hash is admin-approved.
    /// </summary>
    public const string Approved = "Approved";

    /// <summary>
    /// The artifact has no manifest and no matching approval entry.
    /// </summary>
    public const string MissingManifest = "MissingManifest";

    /// <summary>
    /// A file listed in the manifest is missing or has a different SHA-256 hash.
    /// </summary>
    public const string HashMismatch = "HashMismatch";

    /// <summary>
    /// A file exists in the artifact that is not listed in the manifest. Plugin directories
    /// require full coverage of every file; flat DLLs require their resolver steering files
    /// (<c>.deps.json</c>/<c>.runtimeconfig.json</c>) to be listed when present.
    /// </summary>
    public const string UnexpectedFiles = "UnexpectedFiles";

    /// <summary>
    /// The manifest itself is unreadable or violates the required format.
    /// </summary>
    public const string InvalidManifest = "InvalidManifest";
}
