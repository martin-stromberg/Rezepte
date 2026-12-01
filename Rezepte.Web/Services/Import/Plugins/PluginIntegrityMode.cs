namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Well-known plugin integrity enforcement modes.
/// </summary>
public static class PluginIntegrityMode
{
    /// <summary>
    /// Artifacts that fail verification are rejected with <see cref="PluginStatus.IntegrityFailed"/>.
    /// </summary>
    public const string Enforce = "Enforce";

    /// <summary>
    /// Verification failures are logged as warnings but the artifact is loaded anyway.
    /// </summary>
    public const string Audit = "Audit";

    /// <summary>
    /// Integrity verification is disabled entirely.
    /// </summary>
    public const string Disabled = "Disabled";
}
