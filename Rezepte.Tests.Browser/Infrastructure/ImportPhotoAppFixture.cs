using Rezepte.Tests.TestHelpers;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Application fixture for the import file upload browser tests running at the domain root
/// (no <c>PathBase</c>). Before the application process starts, the test-only photo import
/// plugin is placed into the published <c>plugins/Rezepte.Tests.PhotoImportPlugin/</c>
/// directory so the upload can flow through a real external plugin without external AI
/// credentials. Plugin integrity enforcement is disabled because the test-only plugin
/// carries no signed manifest.
/// </summary>
public class ImportPhotoAppFixture : RezepteAppFixture
{
    /// <summary>
    /// The plugin directory name inside the published <c>plugins/</c> directory.
    /// </summary>
    public const string PhotoPluginDirectoryName = "Rezepte.Tests.PhotoImportPlugin";

    private const string PublishDirectoryEnvironmentVariable = "REZEPTE_PUBLISH_DIR";
    private const string PhotoPluginAssemblyName = "Rezepte.Tests.PhotoImportPlugin.dll";
    private const string AbstractionsAssemblyName = "Rezepte.Import.Abstractions.dll";

    /// <summary>
    /// Places the test-only photo import plugin into the published <c>plugins/</c> directory
    /// first so the application's startup discovery already sees it, then starts the
    /// application as usual.
    /// </summary>
    /// <returns>A task that represents the asynchronous initialization operation.</returns>
    public override async ValueTask InitializeAsync()
    {
        PlacePhotoTestPlugin();
        await base.InitializeAsync();
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, string?> GetEnvironmentOverrides()
    {
        return new Dictionary<string, string?>
        {
            ["PluginIntegrity__Mode"] = "Disabled"
        };
    }

    /// <summary>
    /// Stops the application process first, then removes the test-only photo import plugin
    /// directory from the shared publish directory.
    /// </summary>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        RemovePhotoTestPlugin();
    }

    private void PlacePhotoTestPlugin()
    {
        var pluginsRoot = TryResolvePluginsRoot();
        if (pluginsRoot is null)
        {
            return;
        }

        var pluginDirectory = Path.Combine(pluginsRoot, PhotoPluginDirectoryName);
        Directory.CreateDirectory(pluginDirectory);
        CopyTestAssembly(PhotoPluginAssemblyName, pluginDirectory);
        CopyTestAssembly(AbstractionsAssemblyName, pluginDirectory);
    }

    private void RemovePhotoTestPlugin()
    {
        var pluginsRoot = TryResolvePluginsRoot();
        if (pluginsRoot is null)
        {
            return;
        }

        TempDirectoryCleanup.DeleteBestEffort(Path.Combine(pluginsRoot, PhotoPluginDirectoryName));
    }

    private static readonly object PluginCopyLock = new();

    private static void CopyTestAssembly(string assemblyName, string destinationDirectory)
    {
        // Both import fixtures (root and path-base) place the same plugin assemblies into the
        // same shared publish directory and collection fixtures initialize in parallel. The
        // lock serializes the copy, and identical content is skipped entirely: once the first
        // application process has loaded the plugin assembly, the file is locked for writing,
        // so overwriting must be avoided when nothing changed.
        var source = Path.Combine(AppContext.BaseDirectory, assemblyName);
        var destination = Path.Combine(destinationDirectory, assemblyName);
        lock (PluginCopyLock)
        {
            if (File.Exists(destination) && File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(destination)))
            {
                return;
            }

            File.Copy(source, destination, overwrite: true);
        }
    }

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
