using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Rezepte.Web.Entities;
using System.Reflection;
using System.Runtime.Loader;

namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Represents the plugin manager class.
/// </summary>
public sealed class PluginManager : IPluginManager
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostEnvironment _environment;
    private readonly IPluginDirectoryRegistry _directoryRegistry;
    private readonly IPluginIntegrityVerifier _integrityVerifier;
    private readonly ILogger<PluginManager> _logger;
    private readonly string _applicationDirectory;
    private readonly object _syncRoot = new();
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private IReadOnlyDictionary<string, ImportPluginDescriptor> _loadedPlugins = new Dictionary<string, ImportPluginDescriptor>();

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginManager"/> class.
    /// </summary>
    /// <param name="scopeFactory">The scope factory parameter.</param>
    /// <param name="environment">The environment parameter.</param>
    /// <param name="directoryRegistry">The directory registry parameter.</param>
    /// <param name="integrityVerifier">The integrity verifier parameter.</param>
    /// <param name="logger">The logger parameter.</param>
    /// <param name="applicationDirectory">The application directory searched for an additional <c>plugins</c> root, alongside the content root. Defaults to <see cref="AppContext.BaseDirectory"/>.</param>
    public PluginManager(IServiceScopeFactory scopeFactory, IHostEnvironment environment, IPluginDirectoryRegistry directoryRegistry, IPluginIntegrityVerifier integrityVerifier, ILogger<PluginManager> logger, string? applicationDirectory = null)
    {
        _scopeFactory = scopeFactory;
        _environment = environment;
        _directoryRegistry = directoryRegistry;
        _integrityVerifier = integrityVerifier;
        _logger = logger;
        _applicationDirectory = applicationDirectory ?? AppContext.BaseDirectory;
    }

    /// <summary>
    /// Initializes the async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await ReloadAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// reloads the async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task ReloadAsync(CancellationToken ct = default)
    {
        await _lifecycleLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            lock (_syncRoot)
            {
                _loadedPlugins = new Dictionary<string, ImportPluginDescriptor>();
            }

            await InitializeCoreAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    /// <summary>
    /// coordinates the reload async.
    /// </summary>
    /// <param name="replacePlugins">The replace plugins parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    public async Task CoordinateReloadAsync(Func<CancellationToken, Task> replacePlugins, CancellationToken ct = default)
    {
        await _lifecycleLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            lock (_syncRoot)
            {
                _loadedPlugins = new Dictionary<string, ImportPluginDescriptor>();
            }

            await replacePlugins(ct).ConfigureAwait(false);
            await InitializeCoreAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    private async Task InitializeCoreAsync(CancellationToken ct)
    {
        var discovered = DiscoverPlugins();
        lock (_syncRoot)
        {
            _loadedPlugins = discovered
                .Where(p => p.Status == PluginStatus.Loaded && p.HandlerType is not null)
                .GroupBy(p => p.Id)
                .ToDictionary(g => g.Key, SelectPreferredDescriptor);
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        await SynchronizeSettingsAsync(db, discovered, ct).ConfigureAwait(false);
        CleanupPendingDirectories();
    }

    private void CleanupPendingDirectories()
    {
        try
        {
            _directoryRegistry.CleanupMarkedDirectories(_directoryRegistry.LoadState());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not clean up plugin directories marked for deletion.");
        }
    }

    /// <summary>
    /// Gets the active handlers async.
    /// </summary>
    /// <param name="serviceProvider">The service provider parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyList<PluginImportHandler>> GetActiveHandlersAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        await using var lease = await AcquireActiveHandlersAsync(serviceProvider, ct).ConfigureAwait(false);
        return lease.Handlers;
    }

    /// <summary>
    /// acquires the active handlers async.
    /// </summary>
    /// <param name="serviceProvider">The service provider parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<PluginHandlerLease> AcquireActiveHandlersAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        await _lifecycleLock.WaitAsync(ct).ConfigureAwait(false);
        var release = true;
        try
        {
            var handlers = await CreateActiveHandlersAsync(serviceProvider, ct).ConfigureAwait(false);
            release = false;
            return new PluginHandlerLease(handlers, new LifecycleLockReleaser(_lifecycleLock));
        }
        finally
        {
            if (release)
            {
                _lifecycleLock.Release();
            }
        }
    }

    private async Task<IReadOnlyList<PluginImportHandler>> CreateActiveHandlersAsync(IServiceProvider serviceProvider, CancellationToken ct)
    {
        IReadOnlyDictionary<string, ImportPluginDescriptor> loaded;
        lock (_syncRoot)
        {
            loaded = _loadedPlugins;
        }

        var db = serviceProvider.GetRequiredService<RezepteDbContext>();
        var settings = await db.PluginSettings
            .AsNoTracking()
            .Where(p => p.Enabled && p.Status == PluginStatus.Loaded)
            .OrderBy(p => p.OrderIndex)
            .ThenBy(p => p.DisplayName)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var handlers = new List<PluginImportHandler>();
        foreach (var setting in settings)
        {
            if (!loaded.TryGetValue(setting.PluginId, out var plugin) || plugin.HandlerType is null)
            {
                continue;
            }

            try
            {
                var handler = (IImportHandler)ActivatorUtilities.CreateInstance(serviceProvider, plugin.HandlerType);
                handlers.Add(new PluginImportHandler(plugin, handler));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not create import handler for plugin {PluginId}", setting.PluginId);
                await MarkRuntimeFailureAsync(serviceProvider, setting.PluginId, ex.Message, ct).ConfigureAwait(false);
            }
        }

        return handlers;
    }

    /// <summary>
    /// Gets the plugins usability async.
    /// </summary>
    /// <param name="serviceProvider">The service provider parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyDictionary<string, PluginUsabilityResult>> GetPluginsUsabilityAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        IReadOnlyDictionary<string, ImportPluginDescriptor> loaded;
        lock (_syncRoot)
        {
            loaded = _loadedPlugins;
        }

        var results = new Dictionary<string, PluginUsabilityResult>();
        foreach (var descriptor in loaded.Values)
        {
            if (descriptor.PluginType is null)
            {
                continue;
            }

            try
            {
                var plugin = (IImportPlugin)Activator.CreateInstance(descriptor.PluginType)!;
                results[descriptor.Id] = await plugin.CheckUsabilityAsync(serviceProvider, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not determine usability for plugin {PluginId}", descriptor.Id);
                results[descriptor.Id] = new PluginUsabilityResult(false, [new PluginUsabilityIssue("Usability check failed unexpectedly.", null)]);
            }
        }

        return results;
    }

    /// <summary>
    /// discovers the from directory.
    /// </summary>
    /// <param name="pluginRoot">The plugin root parameter.</param>
    /// <param name="unloadAfterDiscovery">The unload after discovery parameter.</param>
    /// <returns>The result.</returns>
    public IReadOnlyList<ImportPluginDescriptor> DiscoverFromDirectory(string pluginRoot, bool unloadAfterDiscovery = false)
    {
        var fullRoot = Path.GetFullPath(pluginRoot);
        if (!Directory.Exists(fullRoot))
        {
            return [];
        }

        return DiscoverExternalPlugins([fullRoot], unloadAfterDiscovery, enforceIntegrity: false).ToList();
    }

    private IReadOnlyList<ImportPluginDescriptor> DiscoverPlugins()
    {
        var plugins = new List<ImportPluginDescriptor>();
        plugins.AddRange(BuiltInImportPluginCatalog.GetPlugins());
        plugins.AddRange(DiscoverExternalPlugins(GetPluginRoots(), useCollectibleLoadContext: false, enforceIntegrity: true));
        return plugins;
    }

    private IEnumerable<ImportPluginDescriptor> DiscoverExternalPlugins(IEnumerable<string> pluginRoots, bool useCollectibleLoadContext, bool enforceIntegrity)
    {
        var verify = enforceIntegrity && !string.Equals(_integrityVerifier.Mode, PluginIntegrityMode.Disabled, StringComparison.Ordinal);

        // The dependency-resolution scope is only restricted in Enforce mode: Audit loads
        // rejected artifacts anyway and Disabled skips verification entirely, so in both
        // modes the resolver keeps its unrestricted default behavior.
        var enforceScope = verify && string.Equals(_integrityVerifier.Mode, PluginIntegrityMode.Enforce, StringComparison.Ordinal);
        var discovered = new List<ImportPluginDescriptor>();
        foreach (var pluginRoot in pluginRoots)
        {
            foreach (var dll in Directory.EnumerateFiles(pluginRoot, "*.dll", SearchOption.TopDirectoryOnly))
            {
                PluginIntegrityInfo? auditInfo = null;
                if (verify)
                {
                    if (IsKnownDependencyAssembly(dll))
                    {
                        continue;
                    }

                    if (CheckIntegrity(_integrityVerifier.VerifyFile(dll), dll, isDirectory: false, out var failure, out auditInfo))
                    {
                        discovered.Add(failure!);
                        continue;
                    }
                }

                // A flat DLL's verified scope covers only itself and its resolver steering
                // files, so every dependency the resolver resolves must be integrity-bound
                // on its own (own sidecar, sibling coverage or administrator approval).
                Func<string, bool>? resolutionGuard = enforceScope ? IsIntegrityBoundFile : null;
                discovered.AddRange(DiscoverFromAssembly(dll, useCollectibleLoadContext, resolutionGuard).Select(d => AttachIntegrityInfo(d, auditInfo)));
            }

            foreach (var directory in GetPluginDirectories(pluginRoot))
            {
                var candidates = GetPluginAssemblyCandidates(directory).ToList();
                if (candidates.Count == 0)
                {
                    continue;
                }

                PluginIntegrityInfo? auditInfo = null;
                if (verify)
                {
                    if (!candidates.All(IsKnownDependencyAssembly)
                        && CheckIntegrity(_integrityVerifier.VerifyDirectory(directory), directory, isDirectory: true, out var failure, out auditInfo))
                    {
                        discovered.Add(failure!);
                        continue;
                    }
                }

                // A verified plugin directory requires full manifest coverage of every file
                // below its root, so the resolver may only resolve artifacts inside it —
                // a manifest-bound deps.json could otherwise point the resolver at
                // unverified files outside the directory.
                Func<string, bool>? resolutionGuard = enforceScope ? path => IsInsideDirectory(path, directory) : null;
                foreach (var dll in candidates)
                {
                    discovered.AddRange(DiscoverFromAssembly(dll, useCollectibleLoadContext, resolutionGuard).Select(d => AttachIntegrityInfo(d, auditInfo)));
                }
            }
        }

        return discovered;
    }

    /// <summary>
    /// Evaluates a verification result: returns <c>true</c> when the artifact must be
    /// rejected (Enforce mode) and <paramref name="failure"/> carries the IntegrityFailed
    /// descriptor. In Audit mode a failure yields <paramref name="auditInfo"/> so the
    /// loaded descriptor carries the failed kind for a localized warning instead of a
    /// raw verifier message, and the artifact is loaded anyway.
    /// </summary>
    /// <param name="result">The result parameter.</param>
    /// <param name="artifactPath">The artifact path parameter.</param>
    /// <param name="isDirectory">The is directory parameter.</param>
    /// <param name="failure">The failure parameter.</param>
    /// <param name="auditInfo">The audit info parameter.</param>
    /// <returns>The result.</returns>
    private bool CheckIntegrity(PluginIntegrityResult result, string artifactPath, bool isDirectory, out ImportPluginDescriptor? failure, out PluginIntegrityInfo? auditInfo)
    {
        failure = null;
        auditInfo = null;
        switch (result.Kind)
        {
            case PluginIntegrityKind.Verified:
                break;
            case PluginIntegrityKind.Approved:
                _logger.LogInformation("Plugin artifact {ArtifactPath} is loaded via an administrator approval.", artifactPath);
                break;
            default:
                if (string.Equals(_integrityVerifier.Mode, PluginIntegrityMode.Audit, StringComparison.Ordinal))
                {
                    _logger.LogWarning(
                        "Plugin artifact {ArtifactPath} failed integrity verification ({Kind}): {Error}. Loading it anyway because audit mode is enabled.",
                        artifactPath,
                        result.Kind,
                        result.Error);
                    auditInfo = new PluginIntegrityInfo(result.Kind, result.ArtifactPath ?? artifactPath, result.ComputedManifestSha256);
                    break;
                }

                var name = isDirectory
                    ? Path.GetFileName(artifactPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                    : Path.GetFileNameWithoutExtension(artifactPath);
                failure = FailedDescriptor(
                    artifactPath,
                    PluginStatus.IntegrityFailed,
                    result.Error ?? $"Plugin integrity verification failed ({result.Kind}).",
                    idName: name,
                    integrity: new PluginIntegrityInfo(result.Kind, result.ArtifactPath ?? artifactPath, result.ComputedManifestSha256));
                return true;
        }

        return false;
    }

    private static ImportPluginDescriptor AttachIntegrityInfo(ImportPluginDescriptor descriptor, PluginIntegrityInfo? integrityInfo)
    {
        return integrityInfo is null ? descriptor : descriptor with { Integrity = descriptor.Integrity ?? integrityInfo };
    }

    private IEnumerable<string> GetPluginDirectories(string pluginRoot)
    {
        var directories = Directory.EnumerateDirectories(pluginRoot);
        if (!_directoryRegistry.IsManagedRoot(pluginRoot))
        {
            // Dot-prefixed directories are infrastructure or hidden locations in every
            // plugin root, not only the managed one. The pending-delete and
            // versioned-directory rules stay scoped to the managed root whose install
            // state they are based on.
            return directories.Where(directory => !(Path.GetFileName(directory) ?? string.Empty).StartsWith('.', StringComparison.Ordinal));
        }

        var state = _directoryRegistry.LoadState();
        var excluded = _directoryRegistry.GetExcludedDirectoryNames(pluginRoot, state);
        return directories.Where(directory => !excluded.Contains(Path.GetFileName(directory) ?? string.Empty));
    }

    private IEnumerable<string> GetPluginRoots()
    {
        var candidates = new[]
        {
            Path.Combine(_environment.ContentRootPath, "plugins"),
            Path.Combine(_applicationDirectory, "plugins")
        };

        return candidates
            .Where(Directory.Exists)
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> GetPluginAssemblyCandidates(string directory)
    {
        var expectedAssembly = Path.Combine(directory, $"{Path.GetFileName(directory)}.dll");
        if (File.Exists(expectedAssembly))
        {
            return [expectedAssembly];
        }

        return Directory.EnumerateFiles(directory, "*.dll", SearchOption.TopDirectoryOnly);
    }

    private IEnumerable<ImportPluginDescriptor> DiscoverFromAssembly(string path, bool useCollectibleLoadContext, Func<string, bool>? isResolvedPathAllowed = null)
    {
        var result = new List<ImportPluginDescriptor>();
        PluginLoadContext? loadContext = null;
        try
        {
            loadContext = new PluginLoadContext(path, useCollectibleLoadContext, isResolvedPathAllowed);
            var assembly = loadContext.LoadFromAssemblyPath(path);
            var pluginTypes = assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(IImportPlugin).IsAssignableFrom(t))
                .ToList();

            if (pluginTypes.Count == 0)
            {
                if (IsKnownDependencyAssembly(path))
                {
                    return result;
                }

                result.Add(FailedDescriptor(path, PluginStatus.Incompatible, "Assembly contains no IImportPlugin implementation."));
                return result;
            }

            foreach (var type in pluginTypes)
            {
                try
                {
                    var plugin = (IImportPlugin?)Activator.CreateInstance(type);
                    if (plugin is null || string.IsNullOrWhiteSpace(plugin.Id))
                    {
                        result.Add(FailedDescriptor(path, PluginStatus.Incompatible, $"Plugin type {type.FullName} has no stable id."));
                        continue;
                    }

                    if (!typeof(IImportHandler).IsAssignableFrom(plugin.HandlerType))
                    {
                        result.Add(new ImportPluginDescriptor(
                            Id: plugin.Id,
                            DisplayName: plugin.DisplayName,
                            Description: plugin.Description,
                            Version: plugin.Version,
                            AssemblyName: assembly.GetName().Name ?? Path.GetFileNameWithoutExtension(path),
                            TypeName: plugin.HandlerType.FullName ?? string.Empty,
                            HandlerType: null,
                            DefaultPriority: plugin.DefaultPriority,
                            Status: PluginStatus.Incompatible,
                            Error: "Configured handler type does not implement IImportHandler.",
                            PluginType: null));
                        continue;
                    }

                    result.Add(new ImportPluginDescriptor(
                        Id: plugin.Id,
                        DisplayName: plugin.DisplayName,
                        Description: plugin.Description,
                        Version: plugin.Version,
                        AssemblyName: assembly.GetName().Name ?? Path.GetFileNameWithoutExtension(path),
                        TypeName: plugin.HandlerType.FullName ?? plugin.HandlerType.Name,
                        HandlerType: useCollectibleLoadContext ? null : plugin.HandlerType,
                        DefaultPriority: plugin.DefaultPriority,
                        Status: PluginStatus.Loaded,
                        Error: null,
                        PluginType: useCollectibleLoadContext ? null : type));
                }
                catch (Exception ex)
                {
                    result.Add(FailedDescriptor(path, PluginStatus.LoadFailed, ex.Message));
                }
            }
        }
        catch (Exception ex)
        {
            result.Add(FailedDescriptor(path, PluginStatus.LoadFailed, ex.Message));
        }
        finally
        {
            if (useCollectibleLoadContext)
            {
                loadContext?.Unload();
            }
        }

        return result;
    }

    private static ImportPluginDescriptor FailedDescriptor(string path, string status, string error, string? idName = null, PluginIntegrityInfo? integrity = null)
    {
        var id = $"{status.ToLowerInvariant()}:{idName ?? Path.GetFileNameWithoutExtension(path)}";
        return new ImportPluginDescriptor(
            Id: id,
            DisplayName: Path.GetFileName(path),
            Description: null,
            Version: "unknown",
            AssemblyName: Path.GetFileName(path),
            TypeName: string.Empty,
            HandlerType: null,
            DefaultPriority: 0,
            Status: status,
            Error: error,
            PluginType: null,
            Integrity: integrity);
    }

    private static bool IsKnownDependencyAssembly(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        return string.Equals(fileName, typeof(IImportPlugin).Assembly.GetName().Name, StringComparison.Ordinal);
    }

    /// <summary>
    /// Flat-DLL resolution guard: a resolved dependency is loadable only when its bytes are
    /// integrity-bound on their own (own sidecar, sibling sidecar coverage or approval).
    /// </summary>
    /// <param name="assemblyPath">The assembly path parameter.</param>
    /// <returns>The result.</returns>
    private bool IsIntegrityBoundFile(string assemblyPath)
    {
        var kind = _integrityVerifier.VerifyFile(assemblyPath).Kind;
        return kind is PluginIntegrityKind.Verified or PluginIntegrityKind.Approved;
    }

    /// <summary>
    /// Directory-plugin resolution guard: a resolved dependency must live inside the
    /// verified plugin directory, whose manifest covers every file below its root.
    /// </summary>
    /// <param name="assemblyPath">The assembly path parameter.</param>
    /// <param name="directory">The directory parameter.</param>
    /// <returns>The result.</returns>
    private static bool IsInsideDirectory(string assemblyPath, string directory)
    {
        var fullDirectory = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(assemblyPath);
        return fullPath.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task SynchronizeSettingsAsync(RezepteDbContext db, IReadOnlyList<ImportPluginDescriptor> discovered, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var existing = await db.PluginSettings.ToDictionaryAsync(p => p.PluginId, ct).ConfigureAwait(false);
        var nextOrder = existing.Count == 0 ? 0 : existing.Values.Max(p => p.OrderIndex) + 1;

        var plugins = discovered.GroupBy(p => p.Id).Select(g => SelectPreferredDescriptor(g));
        if (existing.Count == 0)
        {
            plugins = plugins
                .OrderBy(p => p.DefaultPriority)
                .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Id, StringComparer.Ordinal);
        }

        foreach (var plugin in plugins)
        {
            // The integrity fields are populated for rejected artifacts and for artifacts
            // that were loaded in Audit mode despite a failed verification — in both cases
            // the UI needs the failure kind to render a localized message.
            var integrity = plugin.Status is PluginStatus.IntegrityFailed or PluginStatus.Loaded ? plugin.Integrity : null;
            if (existing.TryGetValue(plugin.Id, out var setting))
            {
                setting.DisplayName = plugin.DisplayName;
                setting.Description = plugin.Description;
                setting.AssemblyName = plugin.AssemblyName;
                setting.TypeName = plugin.TypeName;
                setting.Status = plugin.Status;
                setting.Error = plugin.Error;
                setting.LastSeenAt = now;
                setting.IntegrityFailure = integrity?.Failure;
                setting.IntegrityArtifactPath = integrity?.ArtifactPath;
                setting.IntegrityManifestSha256 = integrity?.ManifestSha256;
            }
            else
            {
                db.PluginSettings.Add(new PluginSetting
                {
                    PluginId = plugin.Id,
                    DisplayName = plugin.DisplayName,
                    Description = plugin.Description,
                    AssemblyName = plugin.AssemblyName,
                    TypeName = plugin.TypeName,
                    Enabled = plugin.Status == PluginStatus.Loaded,
                    OrderIndex = nextOrder++,
                    Status = plugin.Status,
                    Error = plugin.Error,
                    DiscoveredAt = now,
                    LastSeenAt = now,
                    IntegrityFailure = integrity?.Failure,
                    IntegrityArtifactPath = integrity?.ArtifactPath,
                    IntegrityManifestSha256 = integrity?.ManifestSha256
                });
            }
        }

        var discoveredIds = discovered.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var setting in existing.Values.Where(p => !discoveredIds.Contains(p.PluginId)))
        {
            setting.Status = PluginStatus.Missing;
            setting.Error = "Plugin was not found during startup discovery.";
            setting.IntegrityFailure = null;
            setting.IntegrityArtifactPath = null;
            setting.IntegrityManifestSha256 = null;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static ImportPluginDescriptor SelectPreferredDescriptor(IEnumerable<ImportPluginDescriptor> descriptors)
    {
        return descriptors
            .OrderByDescending(p => p.AssemblyName.StartsWith("Rezepte.Import.Plugins.", StringComparison.Ordinal) && !IsPlaceholder(p))
            .ThenBy(p => p.AssemblyName == "Rezepte.Web")
            .First();
    }

    private static bool IsPlaceholder(ImportPluginDescriptor descriptor)
    {
        return descriptor.Version.Contains("placeholder", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task MarkRuntimeFailureAsync(IServiceProvider serviceProvider, string pluginId, string error, CancellationToken ct)
    {
        var db = serviceProvider.GetRequiredService<RezepteDbContext>();
        var setting = await db.PluginSettings.FirstOrDefaultAsync(p => p.PluginId == pluginId, ct).ConfigureAwait(false);
        if (setting is null)
        {
            return;
        }

        setting.Status = PluginStatus.RuntimeFailed;
        setting.Error = error;
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private sealed class PluginLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;
        private readonly Func<string, bool>? _isResolvedPathAllowed;

        public PluginLoadContext(string pluginPath, bool isCollectible, Func<string, bool>? isResolvedPathAllowed = null) : base(isCollectible)
        {
            _resolver = new AssemblyDependencyResolver(pluginPath);
            _isResolvedPathAllowed = isResolvedPathAllowed;
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name == typeof(IImportPlugin).Assembly.GetName().Name)
            {
                return null;
            }

            var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
            if (assemblyPath is null)
            {
                return null;
            }

            // In Enforce mode the resolver may only resolve artifacts inside the verified
            // integrity scope: every file below a verified plugin directory is manifest-
            // bound, and a dependency of a flat DLL must be manifest- or approval-bound on
            // its own. A manifest-bound deps.json can legitimately point outside that
            // scope, so resolution is rejected fail-closed instead of loading unverified
            // bytes.
            if (_isResolvedPathAllowed is not null && !_isResolvedPathAllowed(assemblyPath))
            {
                throw new FileLoadException(
                    $"The plugin dependency '{assemblyName.Name}' resolved to '{assemblyPath}', which is outside the integrity-verified scope of the plugin.",
                    assemblyPath);
            }

            return LoadFromAssemblyPath(assemblyPath);
        }
    }

    private sealed class LifecycleLockReleaser(SemaphoreSlim lifecycleLock) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            lifecycleLock.Release();
            return ValueTask.CompletedTask;
        }
    }
}
