using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;

namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Default <see cref="IPluginIntegrityVerifier"/> implementation. Verifies plugin artifacts
/// against SHA-256 manifests (<c>plugin-manifest.json</c> or a flat-DLL sidecar) or against
/// administrator approvals persisted in <see cref="PluginInstallState.IntegrityApprovals"/>.
/// </summary>
/// <param name="directoryRegistry">The directory registry parameter.</param>
/// <param name="options">The options parameter.</param>
/// <param name="logger">The logger parameter.</param>
/// <returns>The result.</returns>
public sealed class PluginIntegrityVerifier(
    IPluginDirectoryRegistry directoryRegistry,
    IOptions<PluginIntegrityOptions> options,
    ILogger<PluginIntegrityVerifier> logger) : IPluginIntegrityVerifier
{
    /// <summary>
    /// The manifest file name inside a plugin directory.
    /// </summary>
    public const string ManifestFileName = "plugin-manifest.json";

    /// <summary>
    /// The sidecar suffix appended to the full flat DLL file name
    /// (<c>Foo.dll</c> → <c>Foo.dll.manifest.json</c>).
    /// </summary>
    public const string SidecarSuffix = ".manifest.json";

    private const int ManifestFormatVersion = 1;

    private static readonly JsonSerializerOptions ManifestSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<string, byte> _checkedRoots = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public string Mode => NormalizeMode(options.Value.Mode);

    /// <inheritdoc />
    public PluginIntegrityResult VerifyDirectory(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        var fullPath = Path.GetFullPath(directoryPath);
        CheckPluginRootPermissions(Path.GetDirectoryName(fullPath));

        if (!Directory.Exists(fullPath))
        {
            return new PluginIntegrityResult(PluginIntegrityKind.InvalidManifest, $"The plugin directory '{fullPath}' does not exist.", null, fullPath);
        }

        var manifestPath = Path.Combine(fullPath, ManifestFileName);
        if (File.Exists(manifestPath))
        {
            return VerifyAgainstManifest(fullPath, fullPath, manifestPath, enforceUnexpectedFiles: true);
        }

        var manifestSha256 = ComputeDirectoryManifestHash(fullPath);
        var root = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var name = Path.GetFileName(fullPath);
        if (HasMatchingApproval(root, name, manifestSha256))
        {
            return new PluginIntegrityResult(PluginIntegrityKind.Approved, null, manifestSha256, fullPath);
        }

        return new PluginIntegrityResult(
            PluginIntegrityKind.MissingManifest,
            $"The plugin directory '{name}' has no manifest and no matching administrator approval.",
            manifestSha256,
            fullPath);
    }

    /// <inheritdoc />
    public PluginIntegrityResult VerifyFile(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var fullPath = Path.GetFullPath(filePath);
        var root = Path.GetDirectoryName(fullPath);
        CheckPluginRootPermissions(root);

        if (!File.Exists(fullPath))
        {
            return new PluginIntegrityResult(PluginIntegrityKind.InvalidManifest, $"The plugin file '{fullPath}' does not exist.", null, fullPath);
        }

        var sidecarPath = fullPath + SidecarSuffix;
        if (File.Exists(sidecarPath))
        {
            return VerifyAgainstManifest(
                root ?? ".",
                fullPath,
                sidecarPath,
                enforceUnexpectedFiles: false,
                requiredFileName: Path.GetFileName(fullPath),
                enforcedSiblingFileNames: GetResolverSteeringFileNames(Path.GetFileNameWithoutExtension(fullPath)));
        }

        // A flat DLL can be covered by the sidecar of a sibling flat artifact: a
        // hash-matching entry binds its bytes, so it must not report a missing manifest
        // of its own. Its resolver steering files are bound by the same coverage rule —
        // an unlisted one fails closed instead of steering resolution unverified.
        var siblingCoverage = VerifySiblingSidecarCoverage(fullPath);
        if (siblingCoverage is { Kind: PluginIntegrityKind.Verified })
        {
            return siblingCoverage;
        }

        // The approval check runs before a sibling-coverage failure is returned: the
        // approval fingerprint covers the DLL and its resolver steering files, so a
        // matching approval binds everything an unlisted steering file would leave
        // unverified — the artifact must not be rejected past an explicit release.
        var manifestSha256 = ComputeFileManifestHash(fullPath);
        var name = Path.GetFileName(fullPath);
        if (HasMatchingApproval(root ?? string.Empty, name, manifestSha256))
        {
            return new PluginIntegrityResult(PluginIntegrityKind.Approved, null, manifestSha256, fullPath);
        }

        if (siblingCoverage is not null)
        {
            return siblingCoverage;
        }

        return new PluginIntegrityResult(
            PluginIntegrityKind.MissingManifest,
            $"The plugin file '{name}' has no manifest sidecar and no matching administrator approval.",
            manifestSha256,
            fullPath);
    }

    /// <inheritdoc />
    public string WriteManifest(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        var fullPath = Path.GetFullPath(directoryPath);
        var manifest = BuildDirectoryManifest(fullPath);
        var content = SerializeManifest(manifest);
        File.WriteAllText(Path.Combine(fullPath, ManifestFileName), content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return Sha256Hex(Encoding.UTF8.GetBytes(content));
    }

    /// <inheritdoc />
    public string? ComputeArtifactManifestHash(string artifactPath)
    {
        if (string.IsNullOrWhiteSpace(artifactPath))
        {
            return null;
        }

        try
        {
            var fullPath = Path.GetFullPath(artifactPath);
            if (Directory.Exists(fullPath))
            {
                return ComputeDirectoryManifestHash(fullPath);
            }

            if (File.Exists(fullPath))
            {
                return ComputeFileManifestHash(fullPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not compute the manifest hash for plugin artifact {ArtifactPath}", artifactPath);
        }

        return null;
    }

    /// <inheritdoc />
    public string ComputeFileSha256(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        using var stream = File.OpenRead(filePath);
        return Sha256Hex(stream);
    }

    /// <inheritdoc />
    public void ApproveArtifact(string artifactPath, string? approvedBy, string? expectedManifestSha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactPath);
        var fullPath = Path.GetFullPath(artifactPath);
        string manifestSha256;
        string name;
        if (Directory.Exists(fullPath))
        {
            manifestSha256 = ComputeDirectoryManifestHash(fullPath);
            name = Path.GetFileName(fullPath);
        }
        else if (File.Exists(fullPath))
        {
            manifestSha256 = ComputeFileManifestHash(fullPath);
            name = Path.GetFileName(fullPath);
        }
        else
        {
            throw new InvalidOperationException($"The plugin artifact '{artifactPath}' does not exist.");
        }

        // The persisted hash must be exactly the fingerprint the administrator compared:
        // recomputing it here and comparing against the expected value turns a change
        // between display and persistence into a failure instead of silently approving
        // different bytes.
        if (expectedManifestSha256 is not null
            && !string.Equals(manifestSha256, expectedManifestSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"The plugin artifact '{artifactPath}' cannot be approved because its integrity fingerprint changed.");
        }

        var root = Path.GetFullPath(Path.GetDirectoryName(fullPath) ?? ".");
        directoryRegistry.UpdateState(state =>
        {
            state.IntegrityApprovals ??= [];
            var entry = state.IntegrityApprovals.FirstOrDefault(e =>
                string.Equals(e.Root, root, StringComparison.OrdinalIgnoreCase)
                && string.Equals(e.Name, name, StringComparison.Ordinal));
            if (entry is null)
            {
                state.IntegrityApprovals.Add(new PluginIntegrityApprovalEntry
                {
                    Root = root,
                    Name = name,
                    ManifestSha256 = manifestSha256,
                    ApprovedAtUtc = DateTime.UtcNow,
                    ApprovedBy = approvedBy
                });
            }
            else
            {
                entry.ManifestSha256 = manifestSha256;
                entry.ApprovedAtUtc = DateTime.UtcNow;
                entry.ApprovedBy = approvedBy;
            }
        });
    }

    private PluginIntegrityResult VerifyAgainstManifest(
        string baseDirectory,
        string artifactPath,
        string manifestPath,
        bool enforceUnexpectedFiles,
        string? requiredFileName = null,
        IReadOnlyList<string>? enforcedSiblingFileNames = null)
    {
        var manifest = ReadManifest(manifestPath, out var invalidError);
        if (manifest is null)
        {
            return new PluginIntegrityResult(PluginIntegrityKind.InvalidManifest, invalidError, null, artifactPath);
        }

        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            var normalizedPath = file.Path.Replace('\\', '/');
            entries[normalizedPath] = file.Sha256.ToLowerInvariant();
        }

        foreach (var (relativePath, expectedSha256) in entries)
        {
            var filePath = Path.Combine(baseDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(filePath))
            {
                return new PluginIntegrityResult(PluginIntegrityKind.HashMismatch, $"The manifest file '{relativePath}' does not exist.", null, artifactPath);
            }

            var actualSha256 = ComputeFileSha256(filePath);
            if (!string.Equals(actualSha256, expectedSha256, StringComparison.Ordinal))
            {
                return new PluginIntegrityResult(PluginIntegrityKind.HashMismatch, $"The SHA-256 of '{relativePath}' does not match the manifest.", null, artifactPath);
            }
        }

        if (requiredFileName is not null && !entries.ContainsKey(requiredFileName))
        {
            return new PluginIntegrityResult(PluginIntegrityKind.HashMismatch, $"The manifest does not cover the artifact '{requiredFileName}'.", null, artifactPath);
        }

        if (enforceUnexpectedFiles)
        {
            foreach (var filePath in EnumerateFiles(baseDirectory))
            {
                // The manifest file is never part of the entries; the same exclusion is
                // applied when a manifest is built (BuildDirectoryManifest). Every other
                // file must be listed, so resolver-relevant artifacts (.deps.json,
                // .runtimeconfig.json, native libraries) cannot be added unverified.
                if (string.Equals(Path.GetFileName(filePath), ManifestFileName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var relativePath = Path.GetRelativePath(baseDirectory, filePath).Replace('\\', '/');
                if (!entries.ContainsKey(relativePath))
                {
                    return new PluginIntegrityResult(PluginIntegrityKind.UnexpectedFiles, $"The file '{relativePath}' is not listed in the manifest.", null, artifactPath);
                }
            }
        }
        else if (enforcedSiblingFileNames is not null)
        {
            // A flat DLL shares its root with other artifacts, so the sidecar cannot cover
            // the whole directory. Its resolver steering files are the exception: they
            // redirect dependency resolution and must be manifest-covered when present.
            foreach (var siblingName in enforcedSiblingFileNames)
            {
                if (File.Exists(Path.Combine(baseDirectory, siblingName))
                    && !entries.ContainsKey(siblingName))
                {
                    return new PluginIntegrityResult(PluginIntegrityKind.UnexpectedFiles, $"The file '{siblingName}' is not listed in the manifest.", null, artifactPath);
                }
            }
        }

        return new PluginIntegrityResult(PluginIntegrityKind.Verified, null, null, artifactPath);
    }

    /// <summary>
    /// Checks whether a flat DLL without its own sidecar is listed — with a matching hash —
    /// in the sidecar manifest of a sibling flat artifact. Such an entry binds the file's
    /// bytes through the other artifact's manifest, so the file counts as verified even
    /// without a sidecar of its own. Its resolver steering files
    /// (<c>.deps.json</c>/<c>.runtimeconfig.json</c>) must be bound by a hash-matching
    /// sibling entry too when present; an unlisted one reports
    /// <see cref="PluginIntegrityKind.UnexpectedFiles"/> instead of being silently
    /// trusted. Returns <c>null</c> when no sibling manifest binds the file at all.
    /// </summary>
    /// <param name="filePath">The file path parameter.</param>
    /// <returns>The result.</returns>
    private PluginIntegrityResult? VerifySiblingSidecarCoverage(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(directory))
        {
            return null;
        }

        string[] sidecarPaths;
        try
        {
            sidecarPaths = Directory.EnumerateFiles(directory, "*" + SidecarSuffix, SearchOption.TopDirectoryOnly).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        // All sibling manifests are inspected: accepting coverage at the first
        // name-matching entry would make the outcome depend on the file system
        // enumeration order when several sidecars list the same file name.
        var manifests = new List<Dictionary<string, string>>();
        foreach (var siblingSidecarPath in sidecarPaths)
        {
            var manifest = ReadManifest(siblingSidecarPath, out _);
            if (manifest is null)
            {
                continue;
            }

            var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in manifest.Files)
            {
                entries[file.Path.Replace('\\', '/')] = file.Sha256;
            }

            manifests.Add(entries);
        }

        var fileName = Path.GetFileName(filePath);
        if (!IsBoundBySiblingManifests(fileName, filePath, manifests))
        {
            return null;
        }

        foreach (var steeringName in GetResolverSteeringFileNames(Path.GetFileNameWithoutExtension(filePath)))
        {
            var steeringPath = Path.Combine(directory, steeringName);
            if (File.Exists(steeringPath) && !IsBoundBySiblingManifests(steeringName, steeringPath, manifests))
            {
                return new PluginIntegrityResult(
                    PluginIntegrityKind.UnexpectedFiles,
                    $"The resolver steering file '{steeringName}' is not listed in a sibling manifest with a matching hash.",
                    null,
                    filePath);
            }
        }

        return new PluginIntegrityResult(PluginIntegrityKind.Verified, null, null, filePath);
    }

    private bool IsBoundBySiblingManifests(string fileName, string filePath, IReadOnlyList<Dictionary<string, string>> manifests)
    {
        var actualSha256 = ComputeFileSha256(filePath);
        return manifests.Any(entries =>
            entries.TryGetValue(fileName, out var expectedSha256)
            && string.Equals(expectedSha256, actualSha256, StringComparison.OrdinalIgnoreCase));
    }

    private PluginManifest? ReadManifest(string manifestPath, out string? error)
    {
        error = null;
        PluginManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<PluginManifest>(File.ReadAllText(manifestPath), ManifestSerializerOptions);
        }
        catch (JsonException ex)
        {
            error = $"The manifest '{manifestPath}' is not valid JSON: {ex.Message}";
            return null;
        }

        if (manifest is null || manifest.FormatVersion != ManifestFormatVersion || manifest.Files is not { Count: > 0 })
        {
            error = $"The manifest '{manifestPath}' has an unsupported format (expected formatVersion {ManifestFormatVersion} with at least one file).";
            return null;
        }

        foreach (var file in manifest.Files)
        {
            if (string.IsNullOrWhiteSpace(file.Path)
                || Path.IsPathRooted(file.Path)
                || file.Path.Split('/', '\\').Any(segment => segment == "..")
                || !IsHexSha256(file.Sha256))
            {
                error = $"The manifest '{manifestPath}' contains an invalid file entry.";
                return null;
            }
        }

        return manifest;
    }

    private bool HasMatchingApproval(string root, string name, string manifestSha256)
    {
        var state = directoryRegistry.LoadState();
        var normalizedRoot = Path.GetFullPath(root);
        return (state.IntegrityApprovals ?? []).Any(e => IsMatchingApprovalEntry(e, normalizedRoot, name, manifestSha256));
    }

    private bool IsMatchingApprovalEntry(PluginIntegrityApprovalEntry entry, string normalizedRoot, string name, string manifestSha256)
    {
        if (string.IsNullOrWhiteSpace(entry.Root)
            || string.IsNullOrWhiteSpace(entry.Name)
            || entry.Name.IndexOfAny(['/', '\\']) >= 0
            || !IsHexSha256(entry.ManifestSha256)
            || !string.Equals(entry.Name, name, StringComparison.Ordinal)
            || !string.Equals(entry.ManifestSha256, manifestSha256, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // The persisted root can be malformed (e.g. a corrupted .install-state.json);
        // GetFullPath throws for such values — skip the entry instead of aborting discovery.
        try
        {
            return string.Equals(Path.GetFullPath(entry.Root), normalizedRoot, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            logger.LogWarning("Ignoring integrity approval entry for {ApprovalName} whose root cannot be resolved to a path", entry.Name);
            return false;
        }
    }

    private string ComputeDirectoryManifestHash(string directoryPath)
    {
        var manifest = BuildDirectoryManifest(directoryPath);
        return Sha256Hex(Encoding.UTF8.GetBytes(SerializeManifest(manifest)));
    }

    private string ComputeFileManifestHash(string filePath)
    {
        var manifest = BuildFlatArtifactManifest(filePath);
        return Sha256Hex(Encoding.UTF8.GetBytes(SerializeManifest(manifest)));
    }

    /// <summary>
    /// Builds the manifest for a flat DLL artifact: the DLL plus its assembly-dependency
    /// resolver steering files (<c>.deps.json</c>/<c>.runtimeconfig.json</c>) when present,
    /// so approvals and fingerprints bind the resolver configuration, not only the
    /// assembly bytes.
    /// </summary>
    /// <param name="filePath">The file path parameter.</param>
    /// <returns>The result.</returns>
    private PluginManifest BuildFlatArtifactManifest(string filePath)
    {
        var files = new List<PluginManifestFile>
        {
            new() { Path = Path.GetFileName(filePath), Sha256 = ComputeFileSha256(filePath) }
        };
        var directory = Path.GetDirectoryName(filePath) ?? ".";
        foreach (var siblingName in GetResolverSteeringFileNames(Path.GetFileNameWithoutExtension(filePath)))
        {
            var siblingPath = Path.Combine(directory, siblingName);
            if (File.Exists(siblingPath))
            {
                files.Add(new PluginManifestFile { Path = siblingName, Sha256 = ComputeFileSha256(siblingPath) });
            }
        }

        files.Sort((x, y) => string.CompareOrdinal(x.Path, y.Path));
        return new PluginManifest { FormatVersion = ManifestFormatVersion, Files = files };
    }

    /// <summary>
    /// Returns the file names the assembly dependency resolver reads next to the assembly
    /// <paramref name="assemblyName"/> to steer dependency resolution.
    /// </summary>
    /// <param name="assemblyName">The assembly name parameter.</param>
    /// <returns>The result.</returns>
    private static string[] GetResolverSteeringFileNames(string assemblyName)
    {
        return [assemblyName + ".deps.json", assemblyName + ".runtimeconfig.json"];
    }

    private PluginManifest BuildDirectoryManifest(string directoryPath)
    {
        var files = new List<PluginManifestFile>();
        foreach (var filePath in EnumerateFiles(directoryPath))
        {
            if (string.Equals(Path.GetFileName(filePath), ManifestFileName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            files.Add(new PluginManifestFile
            {
                Path = Path.GetRelativePath(directoryPath, filePath).Replace('\\', '/'),
                Sha256 = ComputeFileSha256(filePath)
            });
        }

        files.Sort((x, y) => string.CompareOrdinal(x.Path, y.Path));
        return new PluginManifest { FormatVersion = ManifestFormatVersion, Files = files };
    }

    private static IEnumerable<string> EnumerateFiles(string directoryPath)
    {
        return Directory.EnumerateFiles(directoryPath, "*", SearchOption.AllDirectories);
    }

    /// <summary>
    /// Serializes a manifest in the canonical layout. The same layout must be produced by
    /// the MSBuild <c>GenerateImportPluginManifests</c> target so manifest bytes stay
    /// deterministic across generators.
    /// </summary>
    /// <param name="manifest">The manifest parameter.</param>
    /// <returns>The result.</returns>
    private static string SerializeManifest(PluginManifest manifest)
    {
        var builder = new StringBuilder();
        builder.Append("{\n  \"formatVersion\": ").Append(manifest.FormatVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(",\n  \"files\": [");
        if (manifest.Files.Count == 0)
        {
            builder.Append(" ]\n}\n");
            return builder.ToString();
        }

        builder.Append('\n');
        for (var i = 0; i < manifest.Files.Count; i++)
        {
            var file = manifest.Files[i];
            builder.Append("    { \"path\": ")
                .Append(JsonSerializer.Serialize(file.Path))
                .Append(", \"sha256\": ")
                .Append(JsonSerializer.Serialize(file.Sha256))
                .Append(" }");
            builder.Append(i == manifest.Files.Count - 1 ? '\n' : ',');
            if (i != manifest.Files.Count - 1)
            {
                builder.Append('\n');
            }
        }

        builder.Append("  ]\n}\n");
        return builder.ToString();
    }

    private void CheckPluginRootPermissions(string? rootPath)
    {
        if (!options.Value.VerifyPermissionsOnStartup || OperatingSystem.IsWindows() || string.IsNullOrEmpty(rootPath))
        {
            return;
        }

        var normalizedRoot = Path.GetFullPath(rootPath);
        if (!_checkedRoots.TryAdd(normalizedRoot, 0))
        {
            return;
        }

        try
        {
            if (!Directory.Exists(normalizedRoot))
            {
                return;
            }

            var mode = File.GetUnixFileMode(normalizedRoot);
            if (mode.HasFlag(UnixFileMode.GroupWrite) || mode.HasFlag(UnixFileMode.OtherWrite))
            {
                logger.LogWarning(
                    "Plugin root {PluginRoot} is writable by group or others (mode {Mode}); restrict its permissions so only the service account can write plugin artifacts.",
                    normalizedRoot,
                    mode);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            logger.LogWarning(ex, "Could not check the file permissions of plugin root {PluginRoot}", normalizedRoot);
        }
    }

    private static string NormalizeMode(string? mode)
    {
        return string.Equals(mode, PluginIntegrityMode.Audit, StringComparison.OrdinalIgnoreCase)
            ? PluginIntegrityMode.Audit
            : string.Equals(mode, PluginIntegrityMode.Disabled, StringComparison.OrdinalIgnoreCase)
                ? PluginIntegrityMode.Disabled
                : PluginIntegrityMode.Enforce;
    }

    private static bool IsHexSha256(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64)
        {
            return false;
        }

        foreach (var c in value)
        {
            if (!Uri.IsHexDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    private static string Sha256Hex(byte[] data)
    {
        return Convert.ToHexStringLower(SHA256.HashData(data));
    }

    private static string Sha256Hex(Stream stream)
    {
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
