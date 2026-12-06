using Microsoft.AspNetCore.Hosting;

namespace Rezepte.Tests.TestSupport;

/// <summary>
/// A <see cref="SqliteFileWebApplicationFactory"/> that runs the application with the
/// <c>PathBase</c> configuration set to <c>/rezepte</c>, mirroring the documented
/// reverse-proxy deployment under a URL sub-path. Clients must call paths with the
/// <c>/rezepte</c> prefix; the application's <c>UsePathBase</c> middleware strips it
/// before routing.
/// </summary>
public class PathBaseSqliteFileWebApplicationFactory : SqliteFileWebApplicationFactory
{
    /// <summary>
    /// The path base the application under test is configured with.
    /// </summary>
    public const string PathBase = "/rezepte";

    /// <summary>
    /// Initializes a new instance of the <see cref="PathBaseSqliteFileWebApplicationFactory"/> class.
    /// </summary>
    /// <param name="databasePath">The path of the temporary SQLite database file.</param>
    public PathBaseSqliteFileWebApplicationFactory(string databasePath)
        : base(databasePath)
    {
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("PathBase", PathBase);
    }
}
