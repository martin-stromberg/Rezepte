namespace Rezepte.Web.Configuration;

/// <summary>
/// Options for the plugin integrity verification bound to the <c>PluginIntegrity</c> section.
/// </summary>
public sealed class PluginIntegrityOptions
{
    /// <summary>
    /// Enforcement mode (<see cref="Services.Import.Plugins.PluginIntegrityMode.Enforce"/>,
    /// <see cref="Services.Import.Plugins.PluginIntegrityMode.Audit"/> or
    /// <see cref="Services.Import.Plugins.PluginIntegrityMode.Disabled"/>).
    /// </summary>
    public string Mode { get; set; } = Services.Import.Plugins.PluginIntegrityMode.Enforce;

    /// <summary>
    /// When enabled, the verifier performs a best-effort Unix file mode check on the plugin
    /// roots during the first verification run and logs a warning for group/other writable
    /// directories. Off by default; no effect on Windows.
    /// </summary>
    public bool VerifyPermissionsOnStartup { get; set; }
}
