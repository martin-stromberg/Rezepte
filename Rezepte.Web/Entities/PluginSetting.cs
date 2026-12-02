using Rezepte.Web.Services.Import.Plugins;

namespace Rezepte.Web.Entities;

/// <summary>
/// Represents the plugin setting class.
/// </summary>
public class PluginSetting
{
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string PluginId { get; set; } = string.Empty;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string? Description { get; set; }
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string AssemblyName { get; set; } = string.Empty;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string TypeName { get; set; } = string.Empty;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public bool Enabled { get; set; } = true;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public int OrderIndex { get; set; }
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string Status { get; set; } = PluginStatus.Loaded;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string? Error { get; set; }
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public DateTime DiscoveredAt { get; set; } = DateTime.UtcNow;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    /// <summary>
    /// Gets or sets the <see cref="PluginIntegrityKind"/> value of an integrity failure,
    /// or <c>null</c> when the artifact has no integrity context. It is populated for
    /// <see cref="PluginStatus.IntegrityFailed"/> rejections and for
    /// <see cref="PluginStatus.Loaded"/> plugins that were loaded in Audit mode despite
    /// a failed verification.
    /// </summary>
    public string? IntegrityFailure { get; set; }
    /// <summary>
    /// Gets or sets the rejected or unverified artifact path (plugin directory or flat DLL),
    /// or <c>null</c> when the artifact has no integrity context.
    /// </summary>
    public string? IntegrityArtifactPath { get; set; }
    /// <summary>
    /// Gets or sets the computed manifest fingerprint of the artifact
    /// (for <see cref="PluginIntegrityKind.MissingManifest"/>), or <c>null</c>.
    /// </summary>
    public string? IntegrityManifestSha256 { get; set; }
}
