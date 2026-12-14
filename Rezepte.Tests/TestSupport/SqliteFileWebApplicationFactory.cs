using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web;

namespace Rezepte.Tests.TestSupport;

/// <summary>
/// A <see cref="WebApplicationFactory{TEntryPoint}"/> that runs the application in the
/// Production environment against a temporary SQLite database file and a Data Protection key ring
/// next to it. Both are deleted when the factory is disposed.
/// </summary>
public class SqliteFileWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteFileWebApplicationFactory"/> class.
    /// </summary>
    /// <param name="databasePath">The path of the temporary SQLite database file.</param>
    public SqliteFileWebApplicationFactory(string databasePath)
    {
        _databasePath = databasePath;
        KeyRingPath = databasePath + ".keys";
    }

    /// <summary>
    /// Gets the Data Protection key ring directory used by the application.
    /// </summary>
    public string KeyRingPath { get; }

    /// <summary>
    /// Gets a value indicating whether the database file and key ring are deleted on dispose.
    /// Derived factories that restart the application on the same files return <c>false</c>.
    /// </summary>
    protected virtual bool DeleteFilesOnDispose => true;

    /// <summary>
    /// Creates a client that does not follow redirects.
    /// </summary>
    /// <returns>The anonymous client.</returns>
    public HttpClient CreateAnonymousClient()
        => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(WebHostDefaults.EnvironmentKey, "Production");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-0123456789");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
        builder.UseSetting("DataProtection:KeyRingPath", KeyRingPath);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        SqliteConnection.ClearAllPools();
        if (!DeleteFilesOnDispose)
        {
            return;
        }

        TempDirectoryCleanup.DeleteFileBestEffort(_databasePath);
        TempDirectoryCleanup.DeleteBestEffort(KeyRingPath);
    }
}
