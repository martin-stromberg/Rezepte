using FluentAssertions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.PhotoImportPlugin;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// End-to-end browser tests for the file-based recipe import at the domain root (no
/// <c>PathBase</c>). The upload flows through the real interactive create dialog, the
/// test-only photo import plugin, the import session and the database persistence.
/// </summary>
[Collection(ImportFileUploadTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class ImportFileUploadTests
{
    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly ImportPhotoAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImportFileUploadTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared import-photo application fixture.</param>
    public ImportFileUploadTests(PlaywrightBrowserFixture browserFixture, ImportPhotoAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;
    }

    /// <summary>
    /// Verifies that uploading a multi-megabyte photo file through the create dialog imports
    /// the recipe end to end when the application runs at the domain root.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithoutPathBase_CreatesRecipeFromPhoto()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.BaseAddress);
        var page = pageObject.Page;

        // The per-test file name flows into the recipe title, so this assertion proves this
        // test's own upload even in the fixture database shared with the other tests.
        const string fileName = "photo-import-large-root.png";
        await ImportFileUploadBrowserSession.UploadPhotoAndConfirmAsync(page, ImportPhotoTestFiles.CreatePhotoPng(), fileName);
        var expectedTitle = PhotoImportTestHandler.GetRecipeTitle(fileName);

        // After the dialog reports success, the home page's latest-recipes grid is refreshed
        // and shows the deterministic title of the test plugin.
        var recipeCard = page.Locator($".recipe-card[title='{expectedTitle}']").First;
        await recipeCard.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30000 });

        // Open the recipe and verify the imported content including the image made it into
        // the database.
        await recipeCard.ClickAsync();
        await page.WaitForURLAsync("**/recipes/*", new PageWaitForURLOptions { Timeout = 15000 });
        await Expect(page.Locator("h1, h2").First).ToContainTextAsync(expectedTitle, new LocatorAssertionsToContainTextOptions { Timeout = 30000 });
        (await page.Locator("img.img-fluid").CountAsync()).Should().BeGreaterThan(0, "the imported photo must be attached to the recipe");
    }

    /// <summary>
    /// Verifies that uploading a small photo (below typical multipart buffering thresholds)
    /// also completes the import.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_WithoutPathBase_SmallPhoto_CreatesRecipe()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.BaseAddress);
        var page = pageObject.Page;

        const string fileName = "photo-import-small-root.png";
        await ImportFileUploadBrowserSession.UploadPhotoAndConfirmAsync(page, ImportPhotoTestFiles.CreateSmallPhotoPng(), fileName);

        var recipeCard = page.Locator($".recipe-card[title='{PhotoImportTestHandler.GetRecipeTitle(fileName)}']").First;
        await recipeCard.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Verifies that uploading a text file shows the import failure message
    /// instead of hanging silently instead of starting an import.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task FileUploadImport_TextFile_ShowsErrorMessage()
    {
        await using var pageObject = await ImportFileUploadBrowserSession.StartAsync(_browserFixture, _appFixture, _appFixture.BaseAddress);
        var page = pageObject.Page;

        await page.Locator("#fileInput").SetInputFilesAsync(new FilePayload
        {
            Name = "notes.txt",
            MimeType = "text/plain",
            Buffer = System.Text.Encoding.UTF8.GetBytes("This is not a photo.")
        });

        var messageLocator = page.Locator(".create-menu .text-muted.small");
        await Expect(messageLocator).ToContainTextAsync("Diese Datei oder URL kann nicht importiert werden.", new LocatorAssertionsToContainTextOptions { Timeout = 30000 });

        // The confirmation overlay must never appear for an unsupported file.
        (await page.Locator(".confirm-overlay").CountAsync()).Should().Be(0);
    }
}
