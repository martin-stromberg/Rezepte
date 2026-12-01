using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Rezepte.Import.Abstractions;
using Rezepte.Web.Entities;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Class representing the plugin settings service tests.
/// </summary>
public sealed class PluginSettingsServiceTests : PluginSettingsServiceTestsBase
{
    /// <summary>
    /// Set enabled async should persist activation.
    /// </summary>
    [Fact]
    public async Task SetEnabledAsync_ShouldPersistActivation()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateSetting("plugin-a", 0, true));
        await db.SaveChangesAsync();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService());

        await sut.SetEnabledAsync("plugin-a", false);

        var plugin = await db.PluginSettings.FindAsync("plugin-a");
        plugin!.Enabled.Should().BeFalse();
    }

    /// <summary>
    /// Move async should swap order with neighbor.
    /// </summary>
    [Fact]
    public async Task MoveAsync_ShouldSwapOrderWithNeighbor()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateSetting("plugin-a", 0, true));
        db.PluginSettings.Add(CreateSetting("plugin-b", 1, true));
        await db.SaveChangesAsync();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService());

        await sut.MoveAsync("plugin-b", -1);

        var ordered = await sut.GetPluginsAsync();
        ordered.Select(p => p.PluginId).Should().Equal("plugin-b", "plugin-a");
    }

    /// <summary>
    /// Save source async should canonicalize global source and store pat only in secret store.
    /// </summary>
    [Fact]
    public async Task SaveSourceAsync_ShouldCanonicalizeGlobalSourceAndStorePatOnlyInSecretStore()
    {
        using var db = CreateDb();
        var secrets = new FakeSecretStore();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: true), secrets);

        await sut.SaveSourceAsync(new PluginSourceSaveRequest(
            null,
            "https://github.com/Owner/Repo.git",
            IsPrivate: true,
            Enabled: true,
            TrustConfirmed: true,
            PersonalAccessToken: "ghp_secret"));

        var source = await db.PluginSources.SingleAsync();
        source.RepositoryUrl.Should().Be("https://github.com/Owner/Repo");
        source.Owner.Should().Be("Owner");
        source.Repository.Should().Be("Repo");
        source.SecretName.Should().NotBeNullOrWhiteSpace();
        source.SecretName.Should().NotContain("ghp_secret");
        secrets.Values[source.SecretName!].Should().Be("ghp_secret");

        var item = (await sut.GetSourcesAsync()).Single();
        item.HasSecret.Should().BeTrue();
        item.ToString().Should().NotContain("ghp_secret");
    }

    /// <summary>
    /// Save source async should require trust confirmation for new source.
    /// </summary>
    [Fact]
    public async Task SaveSourceAsync_ShouldRequireTrustConfirmationForNewSource()
    {
        using var db = CreateDb();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: true), new FakeSecretStore());

        var act = () => sut.SaveSourceAsync(new PluginSourceSaveRequest(
            null,
            "https://github.com/owner/repo",
            IsPrivate: false,
            Enabled: true,
            TrustConfirmed: false,
            PersonalAccessToken: null));

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>
    /// Save source async should reject non admin users.
    /// </summary>
    [Fact]
    public async Task SaveSourceAsync_ShouldRejectNonAdminUsers()
    {
        using var db = CreateDb();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: false), new FakeSecretStore());

        var act = () => sut.SaveSourceAsync(new PluginSourceSaveRequest(
            null,
            "https://github.com/owner/repo",
            IsPrivate: false,
            Enabled: true,
            TrustConfirmed: true,
            PersonalAccessToken: null));

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    /// <summary>
    /// Save source async should reject missing http context.
    /// </summary>
    [Fact]
    public async Task SaveSourceAsync_ShouldRejectMissingHttpContext()
    {
        using var db = CreateDb();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), new HttpContextAccessor(), new FakeSecretStore());

        var act = () => sut.SaveSourceAsync(new PluginSourceSaveRequest(
            null,
            "https://github.com/owner/repo",
            IsPrivate: false,
            Enabled: true,
            TrustConfirmed: true,
            PersonalAccessToken: null));

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    /// <summary>
    /// Get plugins async should populate usability for loaded plugins.
    /// </summary>
    [Fact]
    public async Task GetPluginsAsync_ShouldPopulateUsabilityForLoadedPlugins()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateSetting("plugin-a", 0, true));
        await db.SaveChangesAsync();
        var usability = PluginUsabilityResult.Usable;
        var sut = new PluginSettingsService(db, new FakePluginManager(new Dictionary<string, PluginUsabilityResult> { ["plugin-a"] = usability }), CreateServiceProvider(), new FakePluginUpdateService());

        var items = await sut.GetPluginsAsync();

        items.Single(p => p.PluginId == "plugin-a").Usability.Should().Be(usability);
    }

    /// <summary>
    /// Get plugins async should expose usability issues for misconfigured ai plugin.
    /// </summary>
    [Fact]
    public async Task GetPluginsAsync_ShouldExposeUsabilityIssuesForMisconfiguredAiPlugin()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateSetting("ai-url", 0, true));
        await db.SaveChangesAsync();
        var issues = new PluginUsabilityResult(false, [new PluginUsabilityIssue("Gemini authentication is missing.", "Configure a Gemini API key.")]);
        var sut = new PluginSettingsService(db, new FakePluginManager(new Dictionary<string, PluginUsabilityResult> { ["ai-url"] = issues }), CreateServiceProvider(), new FakePluginUpdateService());

        var items = await sut.GetPluginsAsync();

        var item = items.Single(p => p.PluginId == "ai-url");
        item.Usability!.IsUsable.Should().BeFalse();
        item.Usability.Issues.Should().ContainSingle(i => i.Message == "Gemini authentication is missing." && i.Hint == "Configure a Gemini API key.");
    }

    /// <summary>
    /// Get plugins async should report usable for fully configured plugin.
    /// </summary>
    [Fact]
    public async Task GetPluginsAsync_ShouldReportUsableForFullyConfiguredPlugin()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateSetting("ai-url", 0, true));
        await db.SaveChangesAsync();
        var sut = new PluginSettingsService(db, new FakePluginManager(new Dictionary<string, PluginUsabilityResult> { ["ai-url"] = PluginUsabilityResult.Usable }), CreateServiceProvider(), new FakePluginUpdateService());

        var items = await sut.GetPluginsAsync();

        var item = items.Single(p => p.PluginId == "ai-url");
        item.Usability!.IsUsable.Should().BeTrue();
        item.Usability.Issues.Should().BeEmpty();
    }

    /// <summary>
    /// Approve plugin integrity async should approve and reload.
    /// </summary>
    [Fact]
    public async Task ApprovePluginIntegrityAsync_ShouldApproveAndReload()
    {
        var contentRoot = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rezepte-settings-integrity", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            using var db = CreateDb();
            var pluginDir = Directory.CreateDirectory(Path.Combine(contentRoot, "plugins", "Foo")).FullName;
            File.WriteAllText(Path.Combine(pluginDir, "Foo.dll"), "assembly");
            var verifier = Rezepte.Tests.TestHelpers.IntegrityTestHelpers.CreateVerifier(contentRoot);
            var computedHash = verifier.ComputeArtifactManifestHash(pluginDir);
            db.PluginSettings.Add(CreateIntegrityFailedSetting("integrityfailed:Foo", pluginDir, PluginIntegrityKind.MissingManifest, computedHash));
            await db.SaveChangesAsync();
            var manager = new FakePluginManager();
            var sut = new PluginSettingsService(db, manager, CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: true), null, verifier);

            await sut.ApprovePluginIntegrityAsync("integrityfailed:Foo", computedHash!);

            var state = Rezepte.Tests.TestHelpers.IntegrityTestHelpers.CreateRegistry(contentRoot).LoadState();
            state.IntegrityApprovals.Should().ContainSingle(e =>
                e.Name == "Foo" && e.ManifestSha256 == computedHash);
            manager.ReloadCalls.Should().Be(1, "an approval must trigger a plugin reload");
        }
        finally
        {
            Rezepte.Tests.TestHelpers.TempDirectoryCleanup.DeleteBestEffort(contentRoot);
        }
    }

    /// <summary>
    /// Approve plugin integrity async should throw when the artifact changed since display.
    /// </summary>
    [Fact]
    public async Task ApprovePluginIntegrityAsync_ShouldThrow_WhenFingerprintChangedSinceDisplay()
    {
        var contentRoot = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rezepte-settings-integrity", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            using var db = CreateDb();
            var pluginDir = Directory.CreateDirectory(Path.Combine(contentRoot, "plugins", "Foo")).FullName;
            var dllPath = Path.Combine(pluginDir, "Foo.dll");
            File.WriteAllText(dllPath, "assembly");
            var verifier = Rezepte.Tests.TestHelpers.IntegrityTestHelpers.CreateVerifier(contentRoot);
            var displayedHash = verifier.ComputeArtifactManifestHash(pluginDir);
            db.PluginSettings.Add(CreateIntegrityFailedSetting("integrityfailed:Foo", pluginDir, PluginIntegrityKind.MissingManifest, displayedHash));
            await db.SaveChangesAsync();
            var manager = new FakePluginManager();
            var sut = new PluginSettingsService(db, manager, CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: true), null, verifier);
            File.WriteAllText(dllPath, "tampered after display");

            var act = () => sut.ApprovePluginIntegrityAsync("integrityfailed:Foo", displayedHash!);

            await act.Should().ThrowAsync<InvalidOperationException>(
                "the fingerprint shown to the administrator must match the artifact at approval time");
            Rezepte.Tests.TestHelpers.IntegrityTestHelpers.CreateRegistry(contentRoot).LoadState().IntegrityApprovals.Should().BeEmpty(
                "a changed artifact must not be approved blindly");
            manager.ReloadCalls.Should().Be(0);
        }
        finally
        {
            Rezepte.Tests.TestHelpers.TempDirectoryCleanup.DeleteBestEffort(contentRoot);
        }
    }

    /// <summary>
    /// Approve plugin integrity async should throw when not admin.
    /// </summary>
    [Fact]
    public async Task ApprovePluginIntegrityAsync_ShouldThrow_WhenNotAdmin()
    {
        using var db = CreateDb();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: false));

        var act = () => sut.ApprovePluginIntegrityAsync("integrityfailed:Foo", "hash");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    /// <summary>
    /// Approve plugin integrity async should throw when not missing manifest.
    /// </summary>
    [Fact]
    public async Task ApprovePluginIntegrityAsync_ShouldThrow_WhenNotMissingManifest()
    {
        using var db = CreateDb();
        db.PluginSettings.Add(CreateIntegrityFailedSetting("integrityfailed:Hash", "artifact", PluginIntegrityKind.HashMismatch, null));
        db.PluginSettings.Add(CreateIntegrityFailedSetting("loaded-plugin", "artifact", PluginIntegrityKind.Verified, null, PluginStatus.Loaded));
        await db.SaveChangesAsync();
        var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), CreateHttpContextAccessor(isAdmin: true));

        var act = () => sut.ApprovePluginIntegrityAsync("integrityfailed:Hash", "hash");
        var other = () => sut.ApprovePluginIntegrityAsync("loaded-plugin", "hash");

        await act.Should().ThrowAsync<InvalidOperationException>();
        await other.Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>
    /// Get plugins async should expose pending approval hash.
    /// </summary>
    [Fact]
    public async Task GetPluginsAsync_ShouldExposePendingApprovalHash()
    {
        var contentRoot = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "rezepte-settings-integrity", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            using var db = CreateDb();
            var pluginDir = Directory.CreateDirectory(Path.Combine(contentRoot, "plugins", "Foo")).FullName;
            File.WriteAllText(Path.Combine(pluginDir, "Foo.dll"), "assembly");
            var verifier = Rezepte.Tests.TestHelpers.IntegrityTestHelpers.CreateVerifier(contentRoot);
            var computedHash = verifier.ComputeArtifactManifestHash(pluginDir);
            db.PluginSettings.Add(CreateIntegrityFailedSetting("integrityfailed:Foo", pluginDir, PluginIntegrityKind.MissingManifest, computedHash));
            db.PluginSettings.Add(CreateIntegrityFailedSetting("integrityfailed:Hash", "artifact", PluginIntegrityKind.HashMismatch, null));
            db.PluginSettings.Add(CreateSetting("plugin-a", 2, true));
            await db.SaveChangesAsync();
            var sut = new PluginSettingsService(db, new FakePluginManager(), CreateServiceProvider(), new FakePluginUpdateService(), integrityVerifier: verifier);

            var items = await sut.GetPluginsAsync();

            items.Single(p => p.PluginId == "integrityfailed:Foo").PendingApprovalSha256.Should().Be(computedHash);
            items.Single(p => p.PluginId == "integrityfailed:Hash").PendingApprovalSha256.Should().BeNull(
                "only missing-manifest failures may be approved");
            items.Single(p => p.PluginId == "plugin-a").PendingApprovalSha256.Should().BeNull();
        }
        finally
        {
            Rezepte.Tests.TestHelpers.TempDirectoryCleanup.DeleteBestEffort(contentRoot);
        }
    }

    private static PluginSetting CreateIntegrityFailedSetting(string pluginId, string artifactPath, string failure, string? manifestSha256, string status = PluginStatus.IntegrityFailed)
    {
        var setting = CreateSetting(pluginId, 0, false);
        setting.Status = status;
        setting.IntegrityFailure = failure;
        setting.IntegrityArtifactPath = artifactPath;
        setting.IntegrityManifestSha256 = manifestSha256;
        return setting;
    }
}
