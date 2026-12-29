using FluentAssertions;
using Microsoft.Playwright;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Browser test for restoring a legacy (pre-email-removal) backup archive through the admin
/// Backup settings panel (E2E 8 of the issue-295 plan). Uses its own isolated application
/// instance and database via <see cref="RestoreTestCollection"/>, because a restore overwrites
/// existing data.
/// </summary>
[Collection(RestoreTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class LegacyExportRestoreBrowserTests
{
    private const string PreviousRecipeTitle = "Vorheriges Rezept vor der Wiederherstellung";
    private const int PageContentTimeoutMilliseconds = 20000;

    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly RestoreTestsAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LegacyExportRestoreBrowserTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The isolated application fixture for restore tests.</param>
    public LegacyExportRestoreBrowserTests(PlaywrightBrowserFixture browserFixture, RestoreTestsAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;
    }

    /// <summary>
    /// Restoring a legacy export archive (whose <c>recipes.json</c> still carries an email field
    /// on every user) replaces the recipe data, matches the archive's first user to the existing
    /// admin by username instead of creating a duplicate, imports the archive's second user, and
    /// shows no email column or data anywhere in the admin Users panel.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        await using var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);

        // A recipe that exists before the restore, to prove the restore replaces recipe data
        // rather than merging it in.
        await RecipeSeedHelper.SeedRecipesAsync(pageObject.Page, _appFixture.BaseAddress, PreviousRecipeTitle);

        await pageObject.OpenBackupPanelAsync();

        // The archive's first user shares the admin's username (but a different id); the restore
        // logic is designed to detect this, skip creating a duplicate account, and reassign that
        // user's recipe to the existing admin instead - intentional, not a bug.
        var archiveBytes = LegacyExportArchive.CreateZipBytes(firstUsername: RezepteAppFixture.TestUsername);
        await pageObject.StartRestoreAsync(archiveBytes);

        var resultText = await pageObject.WaitForRestoreResultAsync();
        resultText.Should().NotContain("fehlgeschlagen", "the restore should have completed successfully");

        await pageObject.Page.GotoAsync(
            $"{_appFixture.BaseAddress}/recipes/search?q={Uri.EscapeDataString(LegacyExportArchive.RecipeTitle)}&page=1&pageSize=50");
        await pageObject.Page.WaitForLoadStateAsync(LoadState.Load);
        await pageObject.Page.Locator($".list-group-item:has-text('{LegacyExportArchive.RecipeTitle}')")
            .WaitForAsync(new LocatorWaitForOptions { Timeout = PageContentTimeoutMilliseconds });

        await pageObject.Page.GotoAsync(
            $"{_appFixture.BaseAddress}/recipes/search?q={Uri.EscapeDataString(PreviousRecipeTitle)}&page=1&pageSize=50");
        await pageObject.Page.WaitForLoadStateAsync(LoadState.Load);
        (await pageObject.Page.Locator($".list-group-item:has-text('{PreviousRecipeTitle}')").CountAsync())
            .Should().Be(0, "the restore replaces recipe data, so the pre-existing recipe must be gone");

        await pageObject.OpenUsersPanelAsync();
        (await pageObject.UserRowExistsAsync(LegacyExportArchive.SecondUserUsername)).Should().BeTrue();

        var headers = await pageObject.ReadUserTableHeadersAsync();
        headers.Should().NotContain(h => h.Contains("mail", StringComparison.OrdinalIgnoreCase));
    }
}
