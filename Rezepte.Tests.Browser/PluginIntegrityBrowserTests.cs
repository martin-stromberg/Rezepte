using System.IO.Compression;
using FluentAssertions;
using Microsoft.Playwright;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Browser tests for the plugin integrity feature. The application under test runs in Enforce
/// mode against the published output, where the repository plugins carry real manifests while
/// the fixture adds one plugin directory without a manifest (drives the admin approval flow)
/// and one whose manifest contradicts the file hashes (drives the non-approvable failure).
/// </summary>
[Collection(PluginIntegrityTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class PluginIntegrityBrowserTests
{
    private const string Owner = "e2eintegrity";
    private const string PluginDirectoryName = "Rezepte.E2E.PackagePlugin";

    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly PluginIntegrityAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginIntegrityBrowserTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared application fixture.</param>
    public PluginIntegrityBrowserTests(PlaywrightBrowserFixture browserFixture, PluginIntegrityAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;

        // The stub is shared across the collection; every test starts from a defined state.
        _appFixture.GitHubStub.RespondNotFound();
    }

    /// <summary>
    /// Verifies that the repository plugins shipped with the publish output pass manifest
    /// verification and show the Loaded status badge.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task PluginList_WhenRepositoryManifestsAreValid_ShowsLoadedStatus()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        await using var pageObject = await CreatePageObjectAsync();

        var statusText = await pageObject.GetPluginStatusTextAsync(PluginIntegrityAppFixture.LoadedPluginDisplayName);
        statusText.Should().Contain("Geladen",
            "the published plugin manifests must verify cleanly so the repository plugins load");
    }

    /// <summary>
    /// Verifies that a plugin directory whose manifest contradicts the file hashes shows the
    /// IntegrityFailed badge and, unlike a missing manifest, does not offer an approve button.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task PluginList_WhenManifestContradictsFiles_ShowsIntegrityFailedWithoutApproveButton()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        await using var pageObject = await CreatePageObjectAsync();

        var statusText = await pageObject.GetPluginStatusTextAsync(PluginIntegrityAppFixture.TamperedPluginDirectoryName);
        statusText.Should().Contain("Integritätsprüfung fehlgeschlagen",
            "a manifest that contradicts the file hashes must fail verification");

        var approveVisible = await pageObject.IsPluginApproveButtonVisibleAsync(PluginIntegrityAppFixture.TamperedPluginDirectoryName);
        approveVisible.Should().BeFalse(
            "a hash mismatch is a tampering signal and must not be approvable by an admin click");

        var nameCellTitleCount = await pageObject.CountPluginNameCellTitlesAsync(PluginIntegrityAppFixture.TamperedPluginDirectoryName);
        nameCellTitleCount.Should().Be(0,
            "the integrity hint must not leak the raw English verifier text through a tooltip");
    }

    /// <summary>
    /// Verifies the admin approval flow end to end: the missing-manifest plugin shows its
    /// SHA-256 fingerprint and an approve button, the confirmation overlay renders on top of
    /// the page, and confirming persists the approval and loads the plugin.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ApproveButton_WhenManifestMissing_ApprovesAndLoadsPlugin()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        await using var pageObject = await CreatePageObjectAsync();

        var statusText = await pageObject.GetPluginStatusTextAsync(PluginIntegrityAppFixture.NoManifestPluginDirectoryName);
        if (statusText.Contains("Integritätsprüfung fehlgeschlagen", StringComparison.Ordinal))
        {
            // The plugin has not been approved in this run yet: fingerprint and approve button
            // must be visible before the overlay flow is exercised.
            var approveVisible = await pageObject.IsPluginApproveButtonVisibleAsync(PluginIntegrityAppFixture.NoManifestPluginDirectoryName);
            approveVisible.Should().BeTrue("a missing manifest is approvable by an admin");

            await pageObject.ClickPluginApproveButtonAsync(PluginIntegrityAppFixture.NoManifestPluginDirectoryName);

            var overlayVisible = await pageObject.IsApproveOverlayVisibleAsync();
            overlayVisible.Should().BeTrue("the approval overlay must render on top of the page");

            await AssertApproveOverlayInViewportAsync(pageObject.Page);

            // The overlay must show the artifact fingerprint the admin is about to approve.
            var fingerprint = await pageObject.GetApproveOverlayFingerprintAsync();
            fingerprint.Should().MatchRegex("^[0-9a-f]{64}$",
                "the overlay must display the SHA-256 fingerprint of the artifact to approve");

            await pageObject.ConfirmApproveOverlayAsync();

            var alertText = await pageObject.GetAlertTextAsync();
            alertText.Should().Contain("Das Plugin wurde freigegeben.",
                "confirming the overlay must persist the approval and reload the plugins");
        }
        else
        {
            // A previous test in the shared collection already approved the plugin: the
            // persisted approval must have made the directory load like a regular plugin.
            var loadedStatus = await pageObject.GetPluginStatusTextAsync(PluginIntegrityAppFixture.LoadedPluginDisplayName);
            loadedStatus.Should().Contain("Geladen",
                "a persisted approval must let the previously manifest-less plugin load");
        }
    }

    /// <summary>
    /// Verifies that a manual update check fails with the localized digest error when the
    /// release's asset digest does not match the downloaded package bytes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CheckButton_WhenAssetDigestMismatches_ShowsDigestError()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        _appFixture.GitHubStub.RespondWithRelease(
            releaseId: 777,
            tagName: "v9.9.9",
            assetId: 9191,
            assetName: "plugin.zip",
            digest: "sha256:ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff");
        _appFixture.GitHubStub.RespondWithAssetDownload(CreateValidPackageZip());

        await using var pageObject = await PluginSettingsPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await pageObject.NavigateToPluginSettingsAsync();

        const string Repository = "plugin-e2e-digest-mismatch";
        await pageObject.AddSourceAsync($"https://github.com/{Owner}/{Repository}", $"{Owner}/{Repository}", isPrivate: false);
        await pageObject.ClickCheckButtonAsync($"{Owner}/{Repository}");

        var alertText = await pageObject.GetAlertTextAsync();
        alertText.Should().Contain("Der Hash des heruntergeladenen Pakets stimmt nicht mit dem Release-Digest überein.",
            "a contradicting asset digest must abort the install with the localized digest error");
    }

    /// <summary>
    /// Verifies that a manual update check fails with the localized validation error when the
    /// package contains a manifest that contradicts the packaged file hashes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CheckButton_WhenPackageManifestContradicts_ShowsValidationError()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        _appFixture.GitHubStub.RespondWithRelease(releaseId: 778, tagName: "v9.9.9", assetId: 9192, assetName: "plugin.zip");
        _appFixture.GitHubStub.RespondWithAssetDownload(CreateTamperedPackageZip());

        await using var pageObject = await PluginSettingsPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await pageObject.NavigateToPluginSettingsAsync();

        const string Repository = "plugin-e2e-manifest-mismatch";
        await pageObject.AddSourceAsync($"https://github.com/{Owner}/{Repository}", $"{Owner}/{Repository}", isPrivate: false);
        await pageObject.ClickCheckButtonAsync($"{Owner}/{Repository}");

        var alertText = await pageObject.GetAlertTextAsync();
        alertText.Should().Contain("Prüfung fehlgeschlagen.",
            "a package manifest that contradicts the packaged files must fail validation");
        alertText.Should().Contain("does not match the manifest",
            "the failure detail must name the integrity violation");
    }

    /// <summary>
    /// Asserts that the approval overlay lies fully inside the page viewport and that its
    /// content stays inside the overlay box (with a small tolerance for borders and
    /// shadows), following the reference pattern of
    /// <c>BlazorCleanupSmokeTests.AssertDialogContentInViewportAsync</c>. The backdrop is
    /// intentionally not compared: it is <c>position: fixed; inset: 0</c>, so its bounding
    /// box always equals the whole viewport.
    /// </summary>
    /// <param name="page">The page whose overlay bounds are asserted.</param>
    /// <returns>A task that represents the asynchronous assertion operation.</returns>
    private static async Task AssertApproveOverlayInViewportAsync(IPage page)
    {
        const float tolerance = 4f;
        var viewport = page.ViewportSize;
        var overlayRect = await page.Locator(".plugin-approve-overlay").BoundingBoxAsync();
        var contentRect = await page.Locator(".plugin-approve-overlay code").BoundingBoxAsync();

        viewport.Should().NotBeNull("the browser context must run with a fixed viewport");
        overlayRect.Should().NotBeNull("the approval overlay must be rendered");
        contentRect.Should().NotBeNull("the overlay content must be rendered");

        overlayRect!.X.Should().BeGreaterThanOrEqualTo(0 - tolerance, "the overlay must not extend past the left viewport edge");
        overlayRect.Y.Should().BeGreaterThanOrEqualTo(0 - tolerance, "the overlay must not extend past the top viewport edge");
        (overlayRect.X + overlayRect.Width).Should().BeLessThanOrEqualTo(viewport!.Width + tolerance, "the overlay must not extend past the right viewport edge");
        (overlayRect.Y + overlayRect.Height).Should().BeLessThanOrEqualTo(viewport.Height + tolerance, "the overlay must not extend past the bottom viewport edge");

        contentRect!.X.Should().BeGreaterThanOrEqualTo(overlayRect.X - tolerance, "the overlay content must not extend past the overlay's left edge");
        (contentRect.X + contentRect.Width).Should().BeLessThanOrEqualTo(overlayRect.X + overlayRect.Width + tolerance, "the overlay content must not extend past the overlay's right edge");
        (contentRect.Y + contentRect.Height).Should().BeGreaterThan(overlayRect.Y - tolerance, "the overlay content must overlap the overlay");
        contentRect.Y.Should().BeLessThan(overlayRect.Y + overlayRect.Height + tolerance, "the overlay content must overlap the overlay");
    }

    private async Task<PluginSettingsPageObject> CreatePageObjectAsync()
    {
        var pageObject = await PluginSettingsPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await pageObject.NavigateToPluginSettingsAsync();
        return pageObject;
    }

    /// <summary>
    /// Builds a valid plugin package: a plugin directory with the real backup plugin assembly
    /// and its contract assembly.
    /// </summary>
    /// <returns>The ZIP archive bytes.</returns>
    private static byte[] CreateValidPackageZip()
    {
        return CreatePackageZip(includeTamperedManifest: false);
    }

    /// <summary>
    /// Builds a plugin package whose <c>plugin-manifest.json</c> lists bogus SHA-256 hashes,
    /// so the package validator rejects the archive.
    /// </summary>
    /// <returns>The ZIP archive bytes.</returns>
    private static byte[] CreateTamperedPackageZip()
    {
        return CreatePackageZip(includeTamperedManifest: true);
    }

    private static byte[] CreatePackageZip(bool includeTamperedManifest)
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
            if (includeTamperedManifest)
            {
                var manifestEntry = archive.CreateEntry($"{PluginDirectoryName}/plugin-manifest.json");
                using var writer = new StreamWriter(manifestEntry.Open());
                writer.Write(
                    "{\"formatVersion\":1,\"files\":["
                    + "{\"path\":\"Rezepte.Import.Plugins.Backup.dll\",\"sha256\":\""
                    + "0000000000000000000000000000000000000000000000000000000000000000\"}]}");
            }
        }

        return stream.ToArray();
    }
}
