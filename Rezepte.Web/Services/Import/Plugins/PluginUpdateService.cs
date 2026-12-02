using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Rezepte.Web.Entities;

namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// plugins the update service.
/// </summary>
/// <param name="db">The db parameter.</param>
/// <param name="gitHubReleaseClient">The git hub release client parameter.</param>
/// <param name="secretStore">The secret store parameter.</param>
/// <param name="packageValidator">The package validator parameter.</param>
/// <param name="packageInstaller">The package installer parameter.</param>
/// <param name="workspaceProvider">The workspace provider parameter.</param>
/// <param name="integrityVerifier">The integrity verifier parameter.</param>
/// <param name="logger">The logger parameter.</param>
/// <returns>The result.</returns>
public sealed class PluginUpdateService(
    RezepteDbContext db,
    IGitHubReleaseClient gitHubReleaseClient,
    ISystemSecretStore secretStore,
    IPluginPackageValidator packageValidator,
    IPluginPackageInstaller packageInstaller,
    IPluginWorkspaceProvider workspaceProvider,
    IPluginIntegrityVerifier integrityVerifier,
    ILogger<PluginUpdateService> logger) : IPluginUpdateService
{
    private static readonly SemaphoreSlim CheckGate = new(1, 1);

    /// <summary>
    /// Checks the for updates async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task CheckForUpdatesAsync(CancellationToken ct = default)
    {
        await CheckGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var sources = await db.PluginSources
                .Where(s => s.Enabled && s.TrustConfirmed)
                .OrderBy(s => s.Owner)
                .ThenBy(s => s.Repository)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            foreach (var source in sources)
            {
                await ProcessSourceAsync(source, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            CheckGate.Release();
        }
    }

    /// <summary>
    /// Checks a single plugin source for updates.
    /// </summary>
    /// <param name="sourceId">The source id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<PluginUpdateCheckResult> CheckSourceForUpdatesAsync(string sourceId, CancellationToken ct = default)
    {
        await CheckGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var source = await db.PluginSources.FindAsync([sourceId], ct).ConfigureAwait(false);
            if (source is null)
            {
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.SourceNotFound);
            }

            if (!source.Enabled)
            {
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.SourceDisabled);
            }

            if (!source.TrustConfirmed)
            {
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.SourceNotTrusted);
            }

            return await ProcessSourceAsync(source, ct).ConfigureAwait(false);
        }
        finally
        {
            CheckGate.Release();
        }
    }

    private async Task<PluginUpdateCheckResult> ProcessSourceAsync(PluginSource source, CancellationToken ct)
    {
        source.LastCheckedAt = DateTime.UtcNow;
        source.LastError = null;
        source.LastErrorAt = null;
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        try
        {
            var repository = new GitHubRepository(source.Owner, source.Repository, source.RepositoryUrl);
            var token = source.IsPrivate && !string.IsNullOrWhiteSpace(source.SecretName)
                ? await secretStore.GetAsync(source.SecretName, ct).ConfigureAwait(false)
                : null;
            if (source.IsPrivate && string.IsNullOrWhiteSpace(token))
            {
                await MarkSourceFailureAsync(source, PluginUpdateCheckErrors.PrivateSourceNoPat, ct).ConfigureAwait(false);
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.PrivateSourceNoPat);
            }

            var release = await gitHubReleaseClient.GetLatestReleaseAsync(repository, token, ct).ConfigureAwait(false);
            if (release is null || string.IsNullOrWhiteSpace(release.TagName))
            {
                await MarkSourceFailureAsync(source, PluginUpdateCheckErrors.NoPublishedRelease, ct).ConfigureAwait(false);
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.NoPublishedRelease);
            }

            var asset = release.FindZipAsset();
            if (asset is null)
            {
                await UpsertReleaseFailureAsync(source, release, 0, string.Empty, PluginSourceReleaseStatus.ValidationFailed, PluginUpdateCheckErrors.NoZipAsset, ct).ConfigureAwait(false);
                return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.NoZipAsset, release.TagName);
            }

            var existing = await db.PluginSourceReleases
                .FirstOrDefaultAsync(r => r.PluginSourceId == source.Id && r.ReleaseTag == release.TagName && r.AssetId == asset.Id, ct)
                .ConfigureAwait(false);
            if (existing is not null && existing.Status == PluginSourceReleaseStatus.Installed)
            {
                logger.LogInformation("Skipping plugin source {Owner}/{Repository} release {ReleaseTag} because status is {Status}", source.Owner, source.Repository, release.TagName, existing.Status);
                return PluginUpdateCheckResult.NoUpdate(release.TagName, alreadyInstalled: true);
            }

            var record = existing ?? new PluginSourceRelease
            {
                PluginSourceId = source.Id,
                ReleaseTag = release.TagName,
                GitHubReleaseId = release.Id,
                AssetId = asset.Id,
                AssetName = asset.Name,
                Status = PluginSourceReleaseStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            if (existing is null)
            {
                db.PluginSourceReleases.Add(record);
            }
            else if (existing.Status is PluginSourceReleaseStatus.ValidationFailed or PluginSourceReleaseStatus.DownloadFailed or PluginSourceReleaseStatus.InstallFailed or PluginSourceReleaseStatus.ReloadFailed or PluginSourceReleaseStatus.RateLimited)
            {
                logger.LogInformation("Retrying previously failed plugin source {Owner}/{Repository} release {ReleaseTag} with status {Status}", source.Owner, source.Repository, release.TagName, existing.Status);
                existing.Status = PluginSourceReleaseStatus.Pending;
                existing.Error = null;
                existing.ReloadStatus = null;
                existing.ReloadError = null;
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return await DownloadValidateInstallAsync(source, record, asset, token, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Plugin source {Owner}/{Repository} failed", source.Owner, source.Repository);
            await MarkSourceFailureAsync(source, ex.Message, CancellationToken.None).ConfigureAwait(false);
            return PluginUpdateCheckResult.Failed(ex.Message);
        }
    }

    private async Task<PluginUpdateCheckResult> DownloadValidateInstallAsync(PluginSource source, PluginSourceRelease record, GitHubReleaseAsset asset, string? token, CancellationToken ct)
    {
        string? workRoot = null;
        PluginPackageValidationResult? validation = null;
        try
        {
            workRoot = workspaceProvider.CreateWorkDirectory("rezepte-plugin-download");
            var zipPath = Path.Combine(workRoot, asset.Name);
            record.Status = PluginSourceReleaseStatus.Downloading;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await gitHubReleaseClient.DownloadAssetAsync(asset, zipPath, token, ct).ConfigureAwait(false);
            record.DownloadedAt = DateTime.UtcNow;

            if (!TryGetSha256Digest(asset.Digest, out var expectedSha256))
            {
                if (!string.IsNullOrWhiteSpace(asset.Digest))
                {
                    logger.LogWarning(
                        "Release asset {AssetName} declares the unsupported digest '{Digest}'; the downloaded package cannot be verified against it.",
                        asset.Name,
                        asset.Digest);
                }
            }
            else
            {
                var actualSha256 = integrityVerifier.ComputeFileSha256(zipPath);
                if (!string.Equals(actualSha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    record.Status = PluginSourceReleaseStatus.DownloadFailed;
                    record.Error = PluginUpdateCheckErrors.DigestMismatch;
                    await MarkSourceFailureAsync(source, PluginUpdateCheckErrors.DigestMismatch, ct).ConfigureAwait(false);
                    return PluginUpdateCheckResult.Failed(PluginUpdateCheckErrors.DigestMismatch, record.ReleaseTag);
                }

                record.AssetSha256 = actualSha256;
            }

            record.Status = PluginSourceReleaseStatus.Validating;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            validation = await packageValidator.ValidateAsync(zipPath, ct).ConfigureAwait(false);
            if (!validation.Success)
            {
                record.Status = PluginSourceReleaseStatus.ValidationFailed;
                record.Error = validation.Error;
                var error = validation.Error ?? PluginUpdateCheckErrors.ValidationFailed;
                await MarkSourceFailureAsync(source, error, ct).ConfigureAwait(false);
                return PluginUpdateCheckResult.Failed(error, record.ReleaseTag);
            }

            record.ValidatedAt = DateTime.UtcNow;
            record.Status = PluginSourceReleaseStatus.Installing;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await packageInstaller.InstallWithReloadTrackingAsync(validation.PluginDirectories, new PluginPackageInstallOptions(record.ReleaseTag, source.Id), async token =>
            {
                record.Status = PluginSourceReleaseStatus.Reloading;
                record.ReloadStatus = PluginSourceReleaseStatus.Reloading;
                await db.SaveChangesAsync(token).ConfigureAwait(false);
            }, ct).ConfigureAwait(false);

            record.Status = PluginSourceReleaseStatus.Installed;
            record.Error = null;
            record.ManifestSha256 = ComputePackageManifestHash(validation.PluginDirectories);
            record.InstalledAt = DateTime.UtcNow;
            record.ReloadStatus = PluginSourceReleaseStatus.Installed;
            record.ReloadedAt = DateTime.UtcNow;
            record.ReloadError = null;
            source.LastSuccessfulReleaseTag = record.ReleaseTag;
            source.LastError = null;
            source.LastErrorAt = null;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return PluginUpdateCheckResult.Installed(record.ReleaseTag);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            record.Status = ex switch
            {
                GitHubRateLimitException => PluginSourceReleaseStatus.RateLimited,
                PluginPackageInstallException installException => installException.Status,
                _ => record.Status switch
                {
                    PluginSourceReleaseStatus.Downloading => PluginSourceReleaseStatus.DownloadFailed,
                    PluginSourceReleaseStatus.Validating => PluginSourceReleaseStatus.ValidationFailed,
                    PluginSourceReleaseStatus.Reloading => PluginSourceReleaseStatus.ReloadFailed,
                    _ => PluginSourceReleaseStatus.InstallFailed
                }
            };

            if (record.Status == PluginSourceReleaseStatus.ReloadFailed)
            {
                record.ReloadStatus = PluginSourceReleaseStatus.ReloadFailed;
                record.ReloadError = ex.Message;
            }

            record.Error = ex.Message;
            await MarkSourceFailureAsync(source, ex.Message, CancellationToken.None).ConfigureAwait(false);
            return PluginUpdateCheckResult.Failed(ex.Message, record.ReleaseTag);
        }
        finally
        {
            if (validation is not null && Directory.Exists(validation.ExtractedRoot))
            {
                TryDeleteDirectory(validation.ExtractedRoot);
            }

            if (workRoot is not null && Directory.Exists(workRoot))
            {
                TryDeleteDirectory(workRoot);
            }
        }
    }

    /// <summary>
    /// Computes the SHA-256 of the canonically combined package manifest: the UTF-8 text of
    /// ordinal sorted <c>&lt;directoryName&gt;:&lt;manifestSha256&gt;</c> lines — one per plugin
    /// directory, where each hash is the hash of that directory's installed
    /// <c>plugin-manifest.json</c> (adopted package manifest file bytes, or the canonical
    /// manifest the installer will write).
    /// </summary>
    /// <param name="pluginDirectories">The plugin directories parameter.</param>
    /// <returns>The result.</returns>
    private string? ComputePackageManifestHash(IReadOnlyList<string> pluginDirectories)
    {
        var lines = new List<string>();
        foreach (var directory in pluginDirectories)
        {
            var name = Path.GetFileName(directory);
            var manifestPath = Path.Combine(directory, PluginIntegrityVerifier.ManifestFileName);
            var hash = File.Exists(manifestPath)
                ? integrityVerifier.ComputeFileSha256(manifestPath)
                : integrityVerifier.ComputeArtifactManifestHash(directory);
            if (string.IsNullOrWhiteSpace(name) || hash is null)
            {
                return null;
            }

            lines.Add($"{name}:{hash}");
        }

        lines.Sort(StringComparer.Ordinal);
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join('\n', lines))));
    }

    /// <summary>
    /// Extracts the expected SHA-256 hex from an asset <c>digest</c> field
    /// (<c>sha256:&lt;hex&gt;</c>). Other digest algorithms are skipped without verification;
    /// the caller logs a warning so the suspended check is visible.
    /// </summary>
    /// <param name="digest">The digest parameter.</param>
    /// <param name="expectedSha256">The expected sha256 parameter.</param>
    /// <returns>The result.</returns>
    private static bool TryGetSha256Digest(string? digest, out string expectedSha256)
    {
        expectedSha256 = string.Empty;
        const string prefix = "sha256:";
        if (string.IsNullOrWhiteSpace(digest) || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        expectedSha256 = digest[prefix.Length..];
        return true;
    }

    private async Task UpsertReleaseFailureAsync(PluginSource source, GitHubReleaseInfo release, long assetId, string assetName, string status, string error, CancellationToken ct)
    {
        var record = await db.PluginSourceReleases
            .FirstOrDefaultAsync(r => r.PluginSourceId == source.Id && r.ReleaseTag == release.TagName && r.AssetId == assetId, ct)
            .ConfigureAwait(false);
        if (record is null)
        {
            db.PluginSourceReleases.Add(new PluginSourceRelease
            {
                PluginSourceId = source.Id,
                ReleaseTag = release.TagName,
                GitHubReleaseId = release.Id,
                AssetId = assetId,
                AssetName = assetName,
                Status = status,
                Error = error,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            record.Status = status;
            record.Error = error;
        }

        await MarkSourceFailureAsync(source, error, ct).ConfigureAwait(false);
    }

    private async Task MarkSourceFailureAsync(PluginSource source, string error, CancellationToken ct)
    {
        source.LastError = error;
        source.LastErrorAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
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
