namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Represents the plugin integrity result.
/// </summary>
/// <param name="Kind">The <see cref="PluginIntegrityKind"/> value describing the outcome.</param>
/// <param name="Error">A human readable failure description, or <c>null</c>.</param>
/// <param name="ComputedManifestSha256">The SHA-256 of the canonically computed manifest
/// (populated for <see cref="PluginIntegrityKind.MissingManifest"/> artifacts), or <c>null</c>.</param>
/// <param name="ArtifactPath">The verified artifact path (directory or file), or <c>null</c>.</param>
/// <returns>The result.</returns>
public sealed record PluginIntegrityResult(
    string Kind,
    string? Error,
    string? ComputedManifestSha256,
    string? ArtifactPath);
