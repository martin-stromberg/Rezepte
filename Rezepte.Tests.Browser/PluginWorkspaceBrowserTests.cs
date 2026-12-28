using FluentAssertions;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Browser tests for the plugin update work directory fallback. The application under test runs
/// with a broken system temp directory (<c>TMP</c>/<c>TEMP</c>/<c>TMPDIR</c> point below a regular
/// file) and a blocked <c>PluginUpdates:WorkDirectory</c>, so the update check can only succeed
/// through the <c>{ContentRoot}/plugins/.work</c> fallback.
/// </summary>
[Collection(PluginWorkspaceTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class PluginWorkspaceBrowserTests
{
    private const string Owner = "e2eworkspace";

    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly PluginWorkspaceAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginWorkspaceBrowserTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared application fixture.</param>
    public PluginWorkspaceBrowserTests(PlaywrightBrowserFixture browserFixture, PluginWorkspaceAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;

        // The stub and the .work blocker are shared across the collection; every test starts
        // from a defined state so no test inherits a release or a blocker from another test.
        _appFixture.GitHubStub.RespondNotFound();
        if (_appFixture.ApplicationAvailable)
        {
            _appFixture.UnblockPluginsWorkDirectory();
        }
    }

    /// <summary>
    /// Verifies that a manual update check downloads, validates and installs the release package
    /// through the <c>plugins/.work</c> fallback when both the configured work directory and the
    /// system temp directory are unusable.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        _appFixture.GitHubStub.RespondWithRelease(releaseId: 555, tagName: "v9.9.9", assetId: 9090, assetName: "plugin.zip");
        _appFixture.GitHubStub.RespondWithAssetDownload(PluginWorkspaceAppFixture.CreateUpdatePackageZip());

        await using var pageObject = await PluginSettingsPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await pageObject.NavigateToPluginSettingsAsync();

        const string Repository = "plugin-e2e-workspace-fallback";
        await pageObject.AddSourceAsync($"https://github.com/{Owner}/{Repository}", $"{Owner}/{Repository}", isPrivate: false);

        await pageObject.ClickCheckButtonAsync($"{Owner}/{Repository}");

        var alertText = await pageObject.GetAlertTextAsync();
        alertText.Should().Contain("Version v9.9.9 installiert.",
            "the update check must have used the plugins/.work fallback to download, validate and install the package");
    }

    /// <summary>
    /// Verifies that a manual update check shows the localized work-directory error when every
    /// candidate — the configured directory, the system temp directory and the
    /// <c>plugins/.work</c> fallback blocked by a regular file — fails.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CheckButton_WhenAllWorkDirectoryCandidatesFail_ShowsLocalizedError()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        _appFixture.GitHubStub.RespondWithRelease(releaseId: 556, tagName: "v9.9.9", assetId: 9091, assetName: "plugin.zip");
        _appFixture.BlockPluginsWorkDirectory();
        try
        {
            await using var pageObject = await PluginSettingsPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
            await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
            await pageObject.NavigateToPluginSettingsAsync();

            const string Repository = "plugin-e2e-workspace-blocked";
            await pageObject.AddSourceAsync($"https://github.com/{Owner}/{Repository}", $"{Owner}/{Repository}", isPrivate: false);

            await pageObject.ClickCheckButtonAsync($"{Owner}/{Repository}");

            var alertText = await pageObject.GetAlertTextAsync();
            alertText.Should().Contain("Das Arbeitsverzeichnis für die Plugin-Aktualisierung konnte nicht angelegt werden.");
        }
        finally
        {
            _appFixture.UnblockPluginsWorkDirectory();
        }
    }

    /// <summary>
    /// Verifies the fixture's copy logic itself against a small, artificial publish directory
    /// built from scratch in a temp folder — not the shared <c>publish/plugins</c> directory,
    /// which a test must not write to per the "shared output directories" rule in
    /// <c>Docs/testing.md</c>. The artificial source carries one of each kind of entry the copy
    /// logic treats differently: a top-level file, a shipped plugin directory, a non-shipped
    /// (test) plugin directory, a state file directly under <c>plugins</c>, each excluded
    /// runtime directory, and one ordinary subdirectory. Also asserts that the running fixture's
    /// own start directory is not the shared publish directory it started from.
    /// </summary>
    [Fact]
    public void ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory()
    {
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        _appFixture.OwnApplicationDirectory.Should().NotBeNullOrEmpty();
        _appFixture.SharedPublishDirectory.Should().NotBeNullOrEmpty();
        _appFixture.OwnApplicationDirectory.Should().NotBe(_appFixture.SharedPublishDirectory,
            "the fixture must start the application from its own copy, not the shared publish directory");

        var source = Directory.CreateTempSubdirectory("rezepte-plugin-workspace-copy-source-").FullName;
        var copyTarget = Directory.CreateTempSubdirectory("rezepte-plugin-workspace-copy-test-").FullName;

        try
        {
            File.WriteAllText(Path.Combine(source, "Rezepte.Web.dll"), "top-level file");

            var shippedPlugin = Directory.CreateDirectory(Path.Combine(source, "plugins", "Rezepte.Import.Plugins.Fake")).FullName;
            File.WriteAllText(Path.Combine(shippedPlugin, "Rezepte.Import.Plugins.Fake.dll"), "shipped plugin");

            var testPlugin = Directory.CreateDirectory(Path.Combine(source, "plugins", $"Rezepte.E2E.Marker.{Guid.NewGuid():N}")).FullName;
            File.WriteAllText(Path.Combine(testPlugin, "marker.dll"), "test plugin");

            File.WriteAllText(Path.Combine(source, "plugins", ".install-state.json"), "{}");

            foreach (var runtimeDirectory in new[] { "logs", "exports", "updates" })
            {
                var directory = Directory.CreateDirectory(Path.Combine(source, runtimeDirectory)).FullName;
                File.WriteAllText(Path.Combine(directory, "runtime-file.txt"), "runtime data");
            }

            var keyRingDirectory = Directory.CreateDirectory(Path.Combine(source, "data-protection-keys")).FullName;
            File.WriteAllText(Path.Combine(keyRingDirectory, "key-12345.xml"), "<key />");

            var ordinarySubdirectory = Directory.CreateDirectory(Path.Combine(source, "wwwroot", "css")).FullName;
            File.WriteAllText(Path.Combine(ordinarySubdirectory, "site.css"), "body {}");

            PluginWorkspaceAppFixture.CopyApplicationDirectory(source, copyTarget);

            File.Exists(Path.Combine(copyTarget, "Rezepte.Web.dll")).Should().BeTrue(
                "top-level files must be carried over");
            File.Exists(Path.Combine(copyTarget, "plugins", "Rezepte.Import.Plugins.Fake", "Rezepte.Import.Plugins.Fake.dll")).Should().BeTrue(
                "the copy must carry the shipped plugins over");
            Directory.Exists(Path.Combine(copyTarget, "plugins", Path.GetFileName(testPlugin))).Should().BeFalse(
                "the copy must not carry test-plugin directories over");
            File.Exists(Path.Combine(copyTarget, "plugins", ".install-state.json")).Should().BeFalse(
                "the copy must not carry the shared install-state file over");

            foreach (var runtimeDirectory in new[] { "logs", "exports", "updates" })
            {
                Directory.Exists(Path.Combine(copyTarget, runtimeDirectory)).Should().BeFalse(
                    $"the copy must not carry the runtime directory '{runtimeDirectory}' over");
            }

            File.Exists(Path.Combine(copyTarget, "data-protection-keys", "key-12345.xml")).Should().BeTrue(
                "an existing key ring must be carried over so the fixture's application reuses it instead of " +
                "generating a new key under its deliberately broken TMP/TEMP/TMPDIR environment");

            File.Exists(Path.Combine(copyTarget, "wwwroot", "css", "site.css")).Should().BeTrue(
                "ordinary subdirectories must be carried over recursively");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(source);
            TempDirectoryCleanup.DeleteBestEffort(copyTarget);
        }
    }
}
