namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Verifies the integrity of plugin artifacts (plugin directories and flat DLLs) against
/// SHA-256 manifests or administrator approvals, creates manifests and persists approvals.
/// </summary>
public interface IPluginIntegrityVerifier
{
    /// <summary>
    /// Gets the effective <see cref="PluginIntegrityMode"/> value; unknown configured
    /// values fall back to <see cref="PluginIntegrityMode.Enforce"/>.
    /// </summary>
    string Mode { get; }

    /// <summary>
    /// Verifies a plugin directory against its <c>plugin-manifest.json</c> or a matching
    /// administrator approval entry.
    /// </summary>
    /// <param name="directoryPath">The plugin directory path.</param>
    /// <returns>The verification result.</returns>
    PluginIntegrityResult VerifyDirectory(string directoryPath);

    /// <summary>
    /// Verifies a flat plugin DLL against its <c>&lt;file&gt;.manifest.json</c> sidecar or a
    /// matching administrator approval entry.
    /// </summary>
    /// <param name="filePath">The plugin DLL path.</param>
    /// <returns>The verification result.</returns>
    PluginIntegrityResult VerifyFile(string filePath);

    /// <summary>
    /// Computes the canonical manifest for a plugin directory and writes it as
    /// <c>plugin-manifest.json</c>.
    /// </summary>
    /// <param name="directoryPath">The plugin directory path.</param>
    /// <returns>The SHA-256 of the written manifest file (lowercase hex).</returns>
    string WriteManifest(string directoryPath);

    /// <summary>
    /// Computes the SHA-256 of the canonical manifest for an artifact (plugin directory or
    /// flat DLL) without writing anything.
    /// </summary>
    /// <param name="artifactPath">The artifact path (directory or file).</param>
    /// <returns>The lowercase hex SHA-256, or <c>null</c> when the artifact cannot be read.</returns>
    string? ComputeArtifactManifestHash(string artifactPath);

    /// <summary>
    /// Computes the SHA-256 of a single file.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <returns>The lowercase hex SHA-256 of the file content.</returns>
    string ComputeFileSha256(string filePath);

    /// <summary>
    /// Persists an administrator approval for the artifact's computed manifest hash in the
    /// install state's <see cref="PluginInstallState.IntegrityApprovals"/> list (upserted by
    /// artifact root + name).
    /// </summary>
    /// <param name="artifactPath">The artifact path (plugin directory or flat DLL).</param>
    /// <param name="approvedBy">The approving administrator's user name, or <c>null</c>.</param>
    /// <param name="expectedManifestSha256">The manifest fingerprint the administrator was
    /// shown; when given, the freshly computed hash must match it exactly — otherwise the
    /// approval fails instead of persisting a hash that differs from the displayed one.</param>
    void ApproveArtifact(string artifactPath, string? approvedBy, string? expectedManifestSha256 = null);
}
