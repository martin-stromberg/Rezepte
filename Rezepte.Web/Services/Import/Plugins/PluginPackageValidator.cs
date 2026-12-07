using System.IO.Compression;

namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// plugins the package validator.
/// </summary>
/// <param name="pluginManager">The plugin manager parameter.</param>
/// <param name="workspaceProvider">The workspace provider parameter.</param>
/// <param name="integrityVerifier">The integrity verifier parameter.</param>
/// <param name="logger">The logger parameter.</param>
/// <returns>The result.</returns>
public sealed class PluginPackageValidator(IPluginManager pluginManager, IPluginWorkspaceProvider workspaceProvider, IPluginIntegrityVerifier integrityVerifier, ILogger<PluginPackageValidator> logger) : IPluginPackageValidator
{
    private static readonly HashSet<string> AllowedTopLevelFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "README.md",
        "LICENSE",
        "LICENSE.txt",
        "CHANGELOG.md"
    };

    /// <summary>
    /// Validates the async.
    /// </summary>
    /// <param name="zipPath">The zip path parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public Task<PluginPackageValidationResult> ValidateAsync(string zipPath, CancellationToken ct = default)
    {
        // A PluginWorkspaceException propagates deliberately: it is not an IOException, so the
        // caller receives the well-known error constant instead of a generic extraction failure.
        var extractRoot = workspaceProvider.CreateWorkDirectory("rezepte-plugin-package");
        try
        {
            using var archive = ZipFile.OpenRead(zipPath);
            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(entry.FullName))
                {
                    continue;
                }

                var normalizedName = entry.FullName.Replace('\\', '/');
                if (Path.IsPathRooted(normalizedName) || normalizedName.Contains("../", StringComparison.Ordinal) || normalizedName.StartsWith("..", StringComparison.Ordinal))
                {
                    return Task.FromResult(PluginPackageValidationResult.Failed("ZIP archive contains an unsafe path.", extractRoot));
                }

                var destination = Path.GetFullPath(Path.Combine(extractRoot, normalizedName));
                if (!destination.StartsWith(extractRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(destination, extractRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(PluginPackageValidationResult.Failed("ZIP archive escapes the extraction directory.", extractRoot));
                }

                if (normalizedName.EndsWith("/", StringComparison.Ordinal))
                {
                    Directory.CreateDirectory(destination);
                    continue;
                }

                var topLevel = normalizedName.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (topLevel is null)
                {
                    continue;
                }

                if (!normalizedName.Contains('/', StringComparison.Ordinal) && !AllowedTopLevelFiles.Contains(topLevel))
                {
                    return Task.FromResult(PluginPackageValidationResult.Failed($"Unexpected top-level file '{topLevel}'.", extractRoot));
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                entry.ExtractToFile(destination, overwrite: false);
            }

            var pluginDirectories = Directory.EnumerateDirectories(extractRoot)
                .Where(d => Directory.EnumerateFiles(d, "*.dll", SearchOption.TopDirectoryOnly).Any())
                .Select(Path.GetFullPath)
                .ToList();

            if (pluginDirectories.Count == 0)
            {
                return Task.FromResult(PluginPackageValidationResult.Failed("No plugin directory with an assembly was found.", extractRoot));
            }

            // Reject dot-prefixed plugin directory names and verify package manifests strictly
            // before DiscoverFromDirectory loads plugin assemblies into the process.
            foreach (var directory in pluginDirectories)
            {
                var directoryName = Path.GetFileName(directory);
                if (directoryName.StartsWith('.'))
                {
                    return Task.FromResult(PluginPackageValidationResult.Failed($"Plugin directory name '{directoryName}' is not allowed.", extractRoot));
                }

                if (!File.Exists(Path.Combine(directory, PluginIntegrityVerifier.ManifestFileName)))
                {
                    continue;
                }

                var integrityResult = integrityVerifier.VerifyDirectory(directory);
                if (integrityResult.Kind is not (PluginIntegrityKind.Verified or PluginIntegrityKind.Approved))
                {
                    var reason = integrityResult.Error ?? integrityResult.Kind;
                    return Task.FromResult(PluginPackageValidationResult.Failed($"Plugin directory '{directoryName}' failed integrity verification: {reason}", extractRoot));
                }
            }

            var discovered = pluginManager.DiscoverFromDirectory(extractRoot, unloadAfterDiscovery: true);
            if (discovered.Count == 0)
            {
                return Task.FromResult(PluginPackageValidationResult.Failed("Assembly discovery found no plugins.", extractRoot));
            }

            var failures = discovered.Where(p => p.Status != PluginStatus.Loaded).ToList();
            if (failures.Count > 0)
            {
                var error = string.Join("; ", failures.Select(p => $"{p.AssemblyName}: {p.Error ?? p.Status}"));
                return Task.FromResult(PluginPackageValidationResult.Failed(error, extractRoot));
            }

            logger.LogInformation("Validated plugin package {PluginPackage} with {PluginCount} plugin(s)", Path.GetFileName(zipPath), discovered.Count);
            return Task.FromResult(new PluginPackageValidationResult(true, null, extractRoot, pluginDirectories, discovered));
        }
        catch (InvalidDataException ex)
        {
            return Task.FromResult(PluginPackageValidationResult.Failed($"Invalid ZIP archive: {ex.Message}", extractRoot));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(PluginPackageValidationResult.Failed($"Could not extract ZIP archive: {ex.Message}", extractRoot));
        }
        catch
        {
            // Exceptions that propagate (e.g. OperationCanceledException) return no result, so the
            // caller cannot clean up the extraction directory — remove it here best-effort.
            TryDeleteDirectory(extractRoot);
            throw;
        }
    }

    private void TryDeleteDirectory(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not delete temporary plugin directory {PluginDirectory}", directory);
        }
    }
}
