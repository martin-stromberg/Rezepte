using FluentAssertions;
using Microsoft.Playwright;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.PhotoImportPlugin;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// End-to-end browser tests for the file-based recipe import with <c>PathBase=/rezepte</c>,
/// mirroring the documented reverse-proxy deployment under a URL sub-path. This is the
/// regression scenario of issue #254: the multi-megabyte multipart upload must not depend
/// on an HTTP self-call through the public base address.
/// </summary>
[Collection(ImportFileUploadTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class ImportFileUploadPathBaseTests
{
    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly PathBaseImportAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImportFileUploadPathBaseTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared path-base import application fixture.</param>
    public ImportFileUploadPathBaseTests(PlaywrightBrowserFixture browserFixture, PathBaseImportAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;
    }

    /// <summary>
    /// Verifies that uploading a multi-megabyte photo file through the create dialog imports
    /// the recipe end to end when the application runs behind a reverse proxy under
    /// <c>/rezepte</c> (the original failure scenario of issue #254).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithPathBase_CreatesRecipeFromPhoto()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.PublicBaseAddress);
        var page = pageObject.Page;
        page.Url.Should().Contain("/rezepte", "the browser session must run through the path-base prefix");

        // The per-test file name flows into the recipe title, so this assertion proves this
        // test's own upload even in the fixture database shared with the other tests.
        const string fileName = "photo-import-large-pathbase.png";
        await ImportFileUploadBrowserSession.UploadPhotoAndConfirmAsync(page, ImportPhotoTestFiles.CreatePhotoPng(), fileName);
        var expectedTitle = PhotoImportTestHandler.GetRecipeTitle(fileName);

        var recipeCard = page.Locator($".recipe-card[title='{expectedTitle}']").First;
        await recipeCard.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30000 });

        await recipeCard.ClickAsync();
        await page.WaitForURLAsync("**/rezepte/recipes/*", new PageWaitForURLOptions { Timeout = 15000 });
        await Microsoft.Playwright.Assertions.Expect(page.Locator("h1, h2").First)
            .ToContainTextAsync(expectedTitle, new LocatorAssertionsToContainTextOptions { Timeout = 30000 });
        (await page.Locator("img.img-fluid").CountAsync()).Should().BeGreaterThan(0, "the imported photo must be attached to the recipe");
    }

    /// <summary>
    /// Verifies that uploading a small photo (below typical multipart buffering thresholds)
    /// also completes the import when the application runs under <c>PathBase=/rezepte</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithPathBase_SmallPhoto_CreatesRecipe()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.PublicBaseAddress);
        var page = pageObject.Page;

        const string fileName = "photo-import-small-pathbase.png";
        await ImportFileUploadBrowserSession.UploadPhotoAndConfirmAsync(page, ImportPhotoTestFiles.CreateSmallPhotoPng(), fileName);

        var recipeCard = page.Locator($".recipe-card[title='{PhotoImportTestHandler.GetRecipeTitle(fileName)}']").First;
        await recipeCard.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Verifies that the cookbook-scoped file import (started from the cookbook page) also
    /// works with <c>PathBase</c> and that the imported recipe lands in the target cookbook.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithPathBase_InCookbookContext_ShowsRecipeInTargetCookbook()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture, _appFixture.PublicBaseAddress);
        var page = pageObject.Page;

        var cookbookName = $"Import-Ziel {Guid.NewGuid():N}";
        var cookbookId = await CookbookSeedHelper.CreateCookbookAsync(page, _appFixture.PublicBaseAddress, cookbookName);

        await pageObject.GotoAsync($"/cookbooks/{cookbookId}");
        await page.Locator("button[title='Rezept hinzufügen']").ClickAsync();
        await page.Locator(".create-overlay").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });

        const string fileName = "photo-import-cookbook-pathbase.png";
        await ImportFileUploadBrowserSession.UploadPhotoAndConfirmAsync(page, ImportPhotoTestFiles.CreatePhotoPng(), fileName);

        // The cookbook page reloads its recipes after the dialog closes successfully; the
        // imported recipe must be listed in the target cookbook.
        var recipeTitle = page.Locator($".recipe-grid .recipe-title:has-text('{PhotoImportTestHandler.GetRecipeTitle(fileName)}')").First;
        await recipeTitle.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Verifies that uploading a text file with <c>PathBase</c> shows the import failure
    /// message instead of hanging silently instead of starting an import.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithPathBase_TextFile_ShowsErrorMessage()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.PublicBaseAddress);
        var page = pageObject.Page;

        await page.Locator("#fileInput").SetInputFilesAsync(new FilePayload
        {
            Name = "notes.txt",
            MimeType = "text/plain",
            Buffer = System.Text.Encoding.UTF8.GetBytes("This is not a photo.")
        });

        var messageLocator = page.Locator(".create-menu .text-muted.small");
        await Microsoft.Playwright.Assertions.Expect(messageLocator)
            .ToContainTextAsync("Diese Datei oder URL kann nicht importiert werden.", new LocatorAssertionsToContainTextOptions { Timeout = 30000 });

        (await page.Locator(".confirm-overlay").CountAsync()).Should().Be(0);
    }
}
