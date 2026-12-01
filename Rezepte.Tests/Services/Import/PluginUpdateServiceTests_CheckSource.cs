using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Entities;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Tests for <see cref="PluginUpdateService.CheckSourceForUpdatesAsync"/> result mapping and status tracking.
/// </summary>
public sealed class PluginUpdateServiceTests_CheckSource : PluginUpdateServiceTestsBase
{
    /// <summary>
    /// Check source for updates async should install new release and return installed.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldInstallNewReleaseAndReturnInstalled()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github);

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Installed);
        result.IsSuccess.Should().BeTrue();
        result.ReleaseTag.Should().Be("v1");
        result.Error.Should().BeNull();
        result.AlreadyInstalled.Should().BeFalse();

        var record = await db.PluginSourceReleases.SingleAsync();
        record.Status.Should().Be(PluginSourceReleaseStatus.Installed);
        record.ReloadStatus.Should().Be(PluginSourceReleaseStatus.Installed);

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastSuccessfulReleaseTag.Should().Be("v1");
        updated.LastCheckedAt.Should().NotBeNull();
        updated.LastError.Should().BeNull();
        updated.LastErrorAt.Should().BeNull();
    }

    /// <summary>
    /// Check source for updates async should return already installed for installed release.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnAlreadyInstalledForInstalledRelease()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        db.PluginSourceReleases.Add(new PluginSourceRelease
        {
            PluginSourceId = source.Id,
            ReleaseTag = "v1",
            GitHubReleaseId = 1,
            AssetId = 2,
            AssetName = "plugin.zip",
            Status = PluginSourceReleaseStatus.Installed
        });
        await db.SaveChangesAsync();
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github);

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.NoUpdate);
        result.IsSuccess.Should().BeTrue();
        result.AlreadyInstalled.Should().BeTrue();
        result.ReleaseTag.Should().Be("v1");
        github.DownloadCalls.Should().Be(0);
    }

    /// <summary>
    /// Check source for updates async should retry previously failed release.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldRetryPreviouslyFailedRelease()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        db.PluginSourceReleases.Add(new PluginSourceRelease
        {
            PluginSourceId = source.Id,
            ReleaseTag = "v1",
            GitHubReleaseId = 1,
            AssetId = 2,
            AssetName = "plugin.zip",
            Status = PluginSourceReleaseStatus.ValidationFailed,
            Error = "bad package"
        });
        await db.SaveChangesAsync();
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github);

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Installed);
        result.ReleaseTag.Should().Be("v1");
        github.DownloadCalls.Should().Be(1);
        var record = await db.PluginSourceReleases.SingleAsync();
        record.Status.Should().Be(PluginSourceReleaseStatus.Installed);
        record.Error.Should().BeNull();
    }

    /// <summary>
    /// Check source for updates async should return failed when no release found.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnFailedWhenNoReleaseFound()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var github = new FakeGitHubReleaseClient(null);
        var sut = CreateSut(db, github);

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("No published GitHub release was found.");

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be("No published GitHub release was found.");
        updated.LastErrorAt.Should().NotBeNull();
        updated.LastCheckedAt.Should().NotBeNull();
    }

    /// <summary>
    /// Check source for updates async should return failed when release has no zip asset.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnFailedWhenReleaseHasNoZipAsset()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var github = new FakeGitHubReleaseClient(new GitHubReleaseInfo(1, "v1", [new GitHubReleaseAsset(2, "notes.txt", "https://example.invalid/notes.txt")]));
        var sut = CreateSut(db, github);

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.Error.Should().Be("Latest release has no ZIP asset.");

        var record = await db.PluginSourceReleases.SingleAsync();
        record.Status.Should().Be(PluginSourceReleaseStatus.ValidationFailed);
        record.Error.Should().Be("Latest release has no ZIP asset.");

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be("Latest release has no ZIP asset.");
        github.DownloadCalls.Should().Be(0);
    }

    /// <summary>
    /// Check source for updates async should return failed when private source has no pat.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnFailedWhenPrivateSourceHasNoPat()
    {
        using var db = CreateDb();
        var source = AddSource(db, isPrivate: true, secretName: "plugin-source-source-1-pat");
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github, secretStore: new FakeSecretStore(token: null));

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.Error.Should().Be("Private source has no stored PAT.");

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be("Private source has no stored PAT.");
        updated.LastErrorAt.Should().NotBeNull();
        github.LatestReleaseCalls.Should().Be(0);
    }

    /// <summary>
    /// Check source for updates async should return failed on install failure.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnFailedOnInstallFailure()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github, new FailingPackageInstaller(PluginSourceReleaseStatus.ReloadFailed));

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("reload failed");
        result.ReleaseTag.Should().Be("v1");

        var record = await db.PluginSourceReleases.SingleAsync();
        record.Status.Should().Be(PluginSourceReleaseStatus.ReloadFailed);
        record.ReloadStatus.Should().Be(PluginSourceReleaseStatus.ReloadFailed);

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be("reload failed");
        updated.LastErrorAt.Should().NotBeNull();
    }

    /// <summary>
    /// Check source for updates async should return failed on unexpected exception.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnFailedOnUnexpectedException()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var sut = CreateSut(db, new ThrowingGitHubReleaseClient(new InvalidOperationException("github unavailable")));

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.Error.Should().Be("github unavailable");

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be("github unavailable");
        updated.LastErrorAt.Should().NotBeNull();
    }

    /// <summary>
    /// Check source for updates async should return the work directory error and mark the pending
    /// release record as failed when the workspace provider cannot create the download work
    /// directory.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldReturnWorkDirectoryUnavailable_WhenWorkspaceFails()
    {
        using var db = CreateDb();
        var source = AddSource(db);
        var github = new FakeGitHubReleaseClient(CreateRelease("v1"));
        var sut = CreateSut(db, github, workspaceProvider: new ThrowingWorkspaceProvider(new PluginWorkspaceException()));

        var result = await sut.CheckSourceForUpdatesAsync(source.Id);

        result.Outcome.Should().Be(PluginUpdateCheckOutcome.Failed);
        result.Error.Should().Be(PluginUpdateCheckErrors.WorkDirectoryUnavailable);
        result.ReleaseTag.Should().Be("v1");

        var record = await db.PluginSourceReleases.SingleAsync();
        record.Status.Should().Be(PluginSourceReleaseStatus.InstallFailed,
            "a workspace failure after the pending upsert must not leave the record pending without an error");
        record.Error.Should().Be(PluginUpdateCheckErrors.WorkDirectoryUnavailable);

        var updated = await db.PluginSources.FindAsync(source.Id);
        updated!.LastError.Should().Be(PluginUpdateCheckErrors.WorkDirectoryUnavailable);
        updated.LastErrorAt.Should().NotBeNull();
        github.DownloadCalls.Should().Be(0);
    }

    /// <summary>
    /// Check source for updates async should persist asset and manifest sha256.
    /// </summary>
    [Fact]
    public async Task CheckSourceForUpdatesAsync_ShouldPersistAssetAndManifestSha256()
    {
        var contentRoot = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rezepte-update-sha", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            using var db = CreateDb();
            var source = AddSource(db);

            // Build a real two-plugin extraction tree the fake validator returns.
            var extractRoot = Directory.CreateDirectory(Path.Combine(contentRoot, "extracted")).FullName;
            var verifier = IntegrityTestHelpers.CreateVerifier(contentRoot);
            var pluginA = CreatePackagePlugin(extractRoot, "PluginA", verifier);
            var pluginB = CreatePackagePlugin(extractRoot, "PluginB", verifier);

            // FakeGitHubReleaseClient.DownloadAssetAsync writes the text "zip" to the target.
            var zipSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("zip")));
            var github = new FakeGitHubReleaseClient(new GitHubReleaseInfo(1, "v1",
                [new GitHubReleaseAsset(2, "plugin.zip", "https://example.invalid/plugin.zip", Digest: $"sha256:{zipSha256}")]));

            var environment = new IntegrityTestHelpers.TestHostEnvironment(contentRoot);
            var registry = IntegrityTestHelpers.CreateRegistry(contentRoot);
            var installer = new PluginPackageInstaller(
                environment,
                new FakePluginManager(),
                registry,
                new StubWorkspaceProvider(Path.Combine(contentRoot, "installer-work")),
                verifier,
                NullLogger<PluginPackageInstaller>.Instance);
            var sut = CreateSut(
                db,
                github,
                installer,
                workspaceProvider: new StubWorkspaceProvider(Path.Combine(contentRoot, "download-work")),
                integrityVerifier: verifier,
                validator: new FakePackageValidator(extractRoot, [pluginA, pluginB]));

            var result = await sut.CheckSourceForUpdatesAsync(source.Id);

            result.Outcome.Should().Be(PluginUpdateCheckOutcome.Installed);
            var record = await db.PluginSourceReleases.SingleAsync();
            record.Status.Should().Be(PluginSourceReleaseStatus.Installed);
            record.AssetSha256.Should().Be(zipSha256);

            var state = registry.LoadState();
            state.Installs.Should().HaveCount(2);
            var entries = state.Installs;
            var expectedCombined = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
                string.Join('\n', entries.Select(e => $"{e.BaseName}:{e.ManifestSha256}").Order(StringComparer.Ordinal)))));
            record.ManifestSha256.Should().Be(expectedCombined,
                "the persisted package manifest hash is the canonical combination of the installed manifests");
            Directory.Exists(Path.Combine(contentRoot, "plugins", "PluginA@v1", ".")).Should().BeTrue();
            File.Exists(Path.Combine(contentRoot, "plugins", "PluginA@v1", PluginIntegrityVerifier.ManifestFileName)).Should().BeTrue();
            File.Exists(Path.Combine(contentRoot, "plugins", "PluginB@v1", PluginIntegrityVerifier.ManifestFileName)).Should().BeTrue();
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(contentRoot);
        }
    }

    private static string CreatePackagePlugin(string extractRoot, string name, PluginIntegrityVerifier verifier)
    {
        var directory = Directory.CreateDirectory(Path.Combine(extractRoot, name)).FullName;
        File.WriteAllText(Path.Combine(directory, $"{name}.dll"), $"{name}-assembly");
        verifier.WriteManifest(directory);
        return directory;
    }

    private sealed class FakePluginManager : IPluginManager
    {
        public Task InitializeAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<PluginImportHandler>> GetActiveHandlersAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<PluginImportHandler>>([]);
    }
}
