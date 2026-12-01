using Rezepte.Tests.TestHelpers;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Application fixture for the plugin integrity browser tests. Before the application process
/// starts, two additional plugin directories are copied into the published
/// <c>plugins/</c> directory: one valid plugin directory without a manifest (drives the
/// missing-manifest approval flow) and one whose manifest contradicts the file hashes (drives
/// the non-approvable integrity failure). The application runs in Enforce mode; the GitHub API
/// is stubbed by <see cref="GitHubStubServer"/> so package-path tests can drive real digest
/// mismatches through the download path.
/// </summary>
public sealed class PluginIntegrityAppFixture : RezepteAppFixture
{
    /// <summary>
    /// The plugin directory whose files are copied without a manifest.
    /// </summary>
    public const string NoManifestPluginDirectoryName = "Rezepte.E2E.NoManifestPlugin";

    /// <summary>
    /// The plugin directory whose manifest contradicts the file hashes.
    /// </summary>
    public const string TamperedPluginDirectoryName = "Rezepte.E2E.TamperedPlugin";

    /// <summary>
    /// The display name the backup plugin shows after its directory passed the approval flow.
    /// </summary>
    public const string LoadedPluginDisplayName = "Backup";

    private const string PublishDirectoryEnvironmentVariable = "REZEPTE_PUBLISH_DIR";
    private const string BackupAssemblyName = "Rezepte.Import.Plugins.Backup.dll";
    private const string AbstractionsAssemblyName = "Rezepte.Import.Abstractions.dll";
    private const string BogusSha256 = "0000000000000000000000000000000000000000000000000000000000000000";

    private readonly GitHubStubServer _gitHubStub = GitHubStubServer.Start();

    /// <summary>
    /// Gets the local GitHub API stub the application under test is pointed at.
    /// </summary>
    public GitHubStubServer GitHubStub => _gitHubStub;

    /// <summary>
    /// Places the integrity test plugin directories into the published <c>plugins/</c>
    /// directory first so the application's startup discovery already sees them, then starts
    /// the application as usual.
    /// </summary>
    /// <returns>A task that represents the asynchronous initialization operation.</returns>
    public override async ValueTask InitializeAsync()
    {
        PlaceIntegrityTestPlugins();
        await base.InitializeAsync();
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, string?> GetEnvironmentOverrides()
    {
        return new Dictionary<string, string?>
        {
            ["PluginUpdates__GitHubApiBaseUrl"] = _gitHubStub.BaseAddress,
            ["PluginIntegrity__Mode"] = "Enforce"
        };
    }

    /// <summary>
    /// Stops the application process first, then removes the integrity test plugin directories
    /// and the persisted approval state from the shared publish directory, and finally stops
    /// the GitHub stub server.
    /// </summary>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        RemoveIntegrityTestPlugins();
        _gitHubStub.Dispose();
    }

    private void PlaceIntegrityTestPlugins()
    {
        var pluginsRoot = TryResolvePluginsRoot();
        if (pluginsRoot is null)
        {
            return;
        }

        // A leftover approval from a previous run would skip the missing-manifest failure
        // this fixture relies on, so the persisted state is removed before the app starts.
        TempDirectoryCleanup.DeleteFileBestEffort(Path.Combine(pluginsRoot, ".install-state.json"));

        var noManifestDirectory = Path.Combine(pluginsRoot, NoManifestPluginDirectoryName);
        Directory.CreateDirectory(noManifestDirectory);
        CopyTestAssembly(BackupAssemblyName, noManifestDirectory);
        CopyTestAssembly(AbstractionsAssemblyName, noManifestDirectory);

        var tamperedDirectory = Path.Combine(pluginsRoot, TamperedPluginDirectoryName);
        Directory.CreateDirectory(tamperedDirectory);
        CopyTestAssembly(BackupAssemblyName, tamperedDirectory);
        CopyTestAssembly(AbstractionsAssemblyName, tamperedDirectory);
        File.WriteAllText(
            Path.Combine(tamperedDirectory, "plugin-manifest.json"),
            "{\"formatVersion\":1,\"files\":["
            + "{\"path\":\"" + BackupAssemblyName + "\",\"sha256\":\"" + BogusSha256 + "\"},"
            + "{\"path\":\"" + AbstractionsAssemblyName + "\",\"sha256\":\"" + BogusSha256 + "\"}]}");
    }

    private void RemoveIntegrityTestPlugins()
    {
        var pluginsRoot = TryResolvePluginsRoot();
        if (pluginsRoot is null)
        {
            return;
        }

        TempDirectoryCleanup.DeleteBestEffort(Path.Combine(pluginsRoot, NoManifestPluginDirectoryName));
        TempDirectoryCleanup.DeleteBestEffort(Path.Combine(pluginsRoot, TamperedPluginDirectoryName));
        TempDirectoryCleanup.DeleteFileBestEffort(Path.Combine(pluginsRoot, ".install-state.json"));
    }

    private static void CopyTestAssembly(string assemblyName, string destinationDirectory)
    {
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, assemblyName),
            Path.Combine(destinationDirectory, assemblyName),
            overwrite: true);
    }

    /// <summary>
    /// Resolves the <c>plugins/</c> directory of the published application using the same
    /// lookup rules as <see cref="RezepteAppFixture"/> (<c>REZEPTE_PUBLISH_DIR</c> first, then
    /// the default publish output below the repository). Returns <see langword="null"/> when
    /// no publish output exists, in which case the application fixture skips the tests anyway.
    /// </summary>
    /// <returns>The plugins root path, or <see langword="null"/> when not published.</returns>
    private static string? TryResolvePluginsRoot()
    {
        var overrideDirectory = Environment.GetEnvironmentVariable(PublishDirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(overrideDirectory))
        {
            return Path.Combine(overrideDirectory, "plugins");
        }

        var testAssemblyDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        var tfm = testAssemblyDirectory.Name;
        var configuration = testAssemblyDirectory.Parent?.Name ?? "Release";
        var publishDirectory = Path.Combine(
            RepositoryPaths.FindRepositoryRoot().FullName,
            "Rezepte.Web", "bin", configuration, tfm, "publish");
        if (!File.Exists(Path.Combine(publishDirectory, "Rezepte.Web.dll")))
        {
            return null;
        }

        return Path.Combine(publishDirectory, "plugins");
    }
}
