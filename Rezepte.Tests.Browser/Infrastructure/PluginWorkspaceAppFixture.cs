using System.IO.Compression;
using Rezepte.Tests.TestHelpers;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Application fixture for the plugin workspace browser tests. The application process runs with
/// <c>TMP</c>/<c>TEMP</c>/<c>TMPDIR</c> and <c>PluginUpdates:WorkDirectory</c> pointing at paths
/// below a regular file so no work directory can be created there; the update check must fall
/// back to <c>{ContentRoot}/plugins/.work</c>. The GitHub API is stubbed by
/// <see cref="GitHubStubServer"/>, including a binary asset download endpoint for the real
/// download-validate-install path.
/// </summary>
public sealed class PluginWorkspaceAppFixture : RezepteAppFixture
{
    private const string PluginDirectoryName = "Rezepte.E2E.TestPlugin";
    private const string ShippedPluginDirectoryPrefix = "Rezepte.Import.Plugins.";
    private static readonly string[] ExcludedRuntimeDirectories = ["logs", "exports", "updates"];

    private readonly GitHubStubServer _gitHubStub = GitHubStubServer.Start();
    private readonly string _blockerRoot = Directory.CreateTempSubdirectory("rezepte-plugin-workspace-tests-").FullName;
    private readonly string _blockedBasePath;
    private string? _ownApplicationDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginWorkspaceAppFixture"/> class and
    /// prepares the regular file that makes every candidate base path uncreatable.
    /// </summary>
    public PluginWorkspaceAppFixture()
    {
        var blockerFile = Path.Combine(_blockerRoot, "blocker");
        File.WriteAllText(blockerFile, "blocked");
        _blockedBasePath = Path.Combine(blockerFile, "child");
    }

    /// <summary>
    /// Gets the local GitHub API stub the application under test is pointed at.
    /// </summary>
    public GitHubStubServer GitHubStub => _gitHubStub;

    /// <summary>
    /// Gets the shared publish directory this fixture's own application directory was copied
    /// from, or <see langword="null"/> before initialization. Exposed so tests can verify the
    /// copy's isolation against the shared directory directly, without starting a second
    /// application process.
    /// </summary>
    internal string? SharedPublishDirectory { get; private set; }

    /// <summary>
    /// Gets this fixture's own temporary application directory the process was actually started
    /// from, or <see langword="null"/> before initialization. Exposed so tests can assert it is
    /// distinct from <see cref="SharedPublishDirectory"/>.
    /// </summary>
    internal string? OwnApplicationDirectory => _ownApplicationDirectory;

    /// <summary>
    /// Starts the application from its own temporary copy of the publish directory, with only
    /// the shipped <c>Rezepte.Import.Plugins.*</c> plugin directories carried over. This keeps
    /// the shared publish directory's <c>plugins</c> state — including test plugins and
    /// <c>.install-state.json</c> left by other fixtures or by a previous run of this same
    /// fixture — out of reach, so a locked leftover plugin directory cannot block this
    /// fixture's own installation.
    /// </summary>
    /// <param name="publishDirectory">The resolved publish directory.</param>
    /// <returns>The temporary directory the application process is started from.</returns>
    protected override string PrepareApplicationDirectory(string publishDirectory)
    {
        SharedPublishDirectory = publishDirectory;
        _ownApplicationDirectory = Directory.CreateTempSubdirectory("rezepte-plugin-workspace-app-").FullName;
        CopyApplicationDirectory(publishDirectory, _ownApplicationDirectory);
        return _ownApplicationDirectory;
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, string?> GetEnvironmentOverrides()
    {
        return new Dictionary<string, string?>
        {
            ["PluginUpdates__GitHubApiBaseUrl"] = _gitHubStub.BaseAddress,
            ["PluginUpdates__WorkDirectory"] = Path.Combine(_blockedBasePath, "configured"),
            ["TMP"] = Path.Combine(_blockedBasePath, "tmp"),
            ["TEMP"] = Path.Combine(_blockedBasePath, "tmp"),
            ["TMPDIR"] = Path.Combine(_blockedBasePath, "tmp")
        };
    }

    /// <summary>
    /// Builds the release package served by the stub's asset endpoint: a plugin directory with
    /// the real backup plugin assembly and its contract assembly. A clean plugin is required
    /// because the package validator fails on any incompatible descriptor.
    /// </summary>
    /// <returns>The ZIP archive bytes.</returns>
    public static byte[] CreateUpdatePackageZip()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntryFromFile(
                Path.Combine(AppContext.BaseDirectory, "Rezepte.Import.Plugins.Backup.dll"),
                $"{PluginDirectoryName}/Rezepte.Import.Plugins.Backup.dll");
            archive.CreateEntryFromFile(
                Path.Combine(AppContext.BaseDirectory, "Rezepte.Import.Abstractions.dll"),
                $"{PluginDirectoryName}/Rezepte.Import.Abstractions.dll");
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Replaces the <c>.work</c> directory below the published plugins root with a regular file,
    /// so the content-root fallback candidate fails as well.
    /// </summary>
    public void BlockPluginsWorkDirectory()
    {
        var workPath = GetPluginsWorkPath();
        if (Directory.Exists(workPath))
        {
            TempDirectoryCleanup.DeleteBestEffort(workPath);
            if (Directory.Exists(workPath))
            {
                // Assemblies loaded from .work through a collectible load context stay locked
                // until the context is collected, which makes the deletion fail. Renaming the
                // directory still works, because the lock is held on the files, not the path.
                Directory.Move(workPath, $"{workPath}.blocked-{Guid.NewGuid():N}");
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(workPath)!);
        File.WriteAllText(workPath, "blocked");
    }

    /// <summary>
    /// Removes a <c>.work</c> blocker file again; a regular work directory is left untouched.
    /// </summary>
    public void UnblockPluginsWorkDirectory()
    {
        var workPath = GetPluginsWorkPath();
        if (File.Exists(workPath))
        {
            File.Delete(workPath);
        }
    }

    /// <summary>
    /// Stops the application process first, then removes this fixture's own temporary
    /// application directory copy, and finally stops the GitHub stub server.
    /// </summary>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_ownApplicationDirectory is not null)
        {
            TempDirectoryCleanup.DeleteBestEffort(_ownApplicationDirectory);
        }

        _gitHubStub.Dispose();
        TempDirectoryCleanup.DeleteBestEffort(_blockerRoot);
    }

    private string GetPluginsWorkPath()
    {
        var applicationDirectory = ApplicationDirectory
            ?? throw new InvalidOperationException("The application fixture has not been initialized.");
        return Path.Combine(applicationDirectory, "plugins", ".work");
    }

    /// <summary>
    /// Copies the publish directory into the fixture's own application directory. The
    /// <c>plugins</c> directory is special-cased: only the shipped <c>Rezepte.Import.Plugins.*</c>
    /// directories are carried over, so neither test plugins nor <c>.install-state.json</c> reach
    /// the copy. Runtime directories that other, parallel application processes write to
    /// (<c>logs</c>, <c>exports</c>, <c>updates</c>) are not copied. <c>data-protection-keys</c>
    /// is copied like an ordinary subdirectory: starting the fixture's application with an empty
    /// key ring would force it to generate a new key on first use, which fails under this
    /// fixture's deliberately broken <c>TMP</c>/<c>TEMP</c>/<c>TMPDIR</c> environment.
    /// </summary>
    /// <param name="sourceDirectory">The publish directory.</param>
    /// <param name="targetDirectory">The fixture's own application directory.</param>
    internal static void CopyApplicationDirectory(string sourceDirectory, string targetDirectory)
    {
        Directory.CreateDirectory(targetDirectory);
        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            File.Copy(file, Path.Combine(targetDirectory, Path.GetFileName(file)));
        }

        foreach (var directory in Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            var name = Path.GetFileName(directory);
            if (ExcludedRuntimeDirectories.Contains(name, StringComparer.Ordinal))
            {
                continue;
            }

            if (string.Equals(name, "plugins", StringComparison.Ordinal))
            {
                CopyShippedPlugins(directory, Path.Combine(targetDirectory, name));
                continue;
            }

            CopyDirectoryRecursively(directory, Path.Combine(targetDirectory, name));
        }
    }

    private static void CopyShippedPlugins(string sourcePluginsDirectory, string targetPluginsDirectory)
    {
        Directory.CreateDirectory(targetPluginsDirectory);
        foreach (var pluginDirectory in Directory.EnumerateDirectories(
            sourcePluginsDirectory, $"{ShippedPluginDirectoryPrefix}*", SearchOption.TopDirectoryOnly))
        {
            CopyDirectoryRecursively(pluginDirectory, Path.Combine(targetPluginsDirectory, Path.GetFileName(pluginDirectory)));
        }
    }

    private static void CopyDirectoryRecursively(string sourceDirectory, string targetDirectory)
    {
        Directory.CreateDirectory(targetDirectory);
        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            File.Copy(file, Path.Combine(targetDirectory, Path.GetFileName(file)));
        }

        foreach (var directory in Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            CopyDirectoryRecursively(directory, Path.Combine(targetDirectory, Path.GetFileName(directory)));
        }
    }
}
