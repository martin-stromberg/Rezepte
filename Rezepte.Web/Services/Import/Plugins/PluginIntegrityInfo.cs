namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Integrity context attached to an <see cref="ImportPluginDescriptor"/>: for
/// <see cref="PluginStatus.IntegrityFailed"/> plugins it describes the rejection, for
/// <see cref="PluginStatus.Loaded"/> plugins it marks an artifact that was loaded in
/// Audit mode despite a failed verification.
/// </summary>
/// <param name="Failure">The <see cref="PluginIntegrityKind"/> value of the failure.</param>
/// <param name="ArtifactPath">The rejected artifact path (directory or file), or <c>null</c>.</param>
/// <param name="ManifestSha256">The computed manifest fingerprint
/// (for <see cref="PluginIntegrityKind.MissingManifest"/>), or <c>null</c>.</param>
/// <returns>The result.</returns>
public sealed record PluginIntegrityInfo(
    string? Failure,
    string? ArtifactPath,
    string? ManifestSha256);
