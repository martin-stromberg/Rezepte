namespace Rezepte.Web.Configuration;

/// <summary>
/// Storage settings of the ASP.NET Core Data Protection key ring.
/// </summary>
public sealed class DataProtectionKeyRingOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "DataProtection";

    /// <summary>
    /// Stable Data Protection application name; independent of the installation path.
    /// </summary>
    public const string ApplicationName = "Rezepte";

    /// <summary>
    /// Key ring directory used when <see cref="KeyRingPath"/> is not configured, relative to the content root.
    /// </summary>
    public const string DefaultKeyRingPath = "data-protection-keys";

    /// <summary>
    /// Directory of the key ring. Relative paths are resolved against the content root.
    /// </summary>
    public string? KeyRingPath { get; set; }

    /// <summary>
    /// Directory of the key ring written by versions before the explicit configuration. When not set, the
    /// platform default location (user profile, registry) is used. Only read to migrate stored plugin secrets.
    /// </summary>
    public string? LegacyKeyRingPath { get; set; }
}
