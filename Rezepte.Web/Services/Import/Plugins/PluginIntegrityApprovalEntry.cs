namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Single administrator approval entry persisted in
/// <see cref="PluginInstallState.IntegrityApprovals"/>.
/// </summary>
public sealed class PluginIntegrityApprovalEntry
{
    /// <summary>
    /// Gets or sets the normalized plugin root path containing the approved artifact.
    /// </summary>
    public string Root { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the approved artifact name (plugin directory name or flat DLL file name).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SHA-256 of the canonically computed artifact manifest.
    /// </summary>
    public string ManifestSha256 { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the artifact was approved.
    /// </summary>
    public DateTime ApprovedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets the user name of the approving administrator, or <c>null</c>.
    /// </summary>
    public string? ApprovedBy { get; set; }
}
