namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Deserializable representation of a <c>plugin-manifest.json</c> file.
/// </summary>
public sealed class PluginManifest
{
    /// <summary>
    /// Gets or sets the manifest format version (currently <c>1</c>).
    /// </summary>
    public int FormatVersion { get; set; }

    /// <summary>
    /// Gets or sets the hashed file entries of the plugin directory.
    /// </summary>
    public List<PluginManifestFile> Files { get; set; } = [];
}

/// <summary>
/// Single hashed file entry of a <see cref="PluginManifest"/>.
/// </summary>
public sealed class PluginManifestFile
{
    /// <summary>
    /// Gets or sets the file path relative to the manifest directory (forward slashes).
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the lowercase hexadecimal SHA-256 hash of the file content.
    /// </summary>
    public string Sha256 { get; set; } = string.Empty;
}
