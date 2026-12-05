namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Application fixture for the import file upload browser tests running with
/// <c>PathBase=/rezepte</c>, mirroring the documented reverse-proxy deployment under a URL
/// sub-path. Browser navigation and API seeding must use <see cref="PublicBaseAddress"/>,
/// which includes the path prefix.
/// </summary>
public sealed class PathBaseImportAppFixture : ImportPhotoAppFixture
{
    /// <summary>
    /// The path base the application under test is configured with.
    /// </summary>
    public const string PathBase = "/rezepte";

    /// <summary>
    /// Gets the effective public base address including the path prefix. Login, navigation
    /// and API seeding for the path-base tests must use this address instead of
    /// <see cref="RezepteAppFixture.BaseAddress"/>.
    /// </summary>
    /// <value>The base address including the configured path prefix.</value>
    public string PublicBaseAddress => BaseAddress.TrimEnd('/') + PathBase;

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, string?> GetEnvironmentOverrides()
    {
        var overrides = new Dictionary<string, string?>(base.GetEnvironmentOverrides())
        {
            ["PathBase"] = PathBase
        };
        return overrides;
    }
}
