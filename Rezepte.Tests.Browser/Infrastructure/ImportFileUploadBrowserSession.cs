using Microsoft.Playwright;
using Rezepte.Tests.PhotoImportPlugin;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Shared helpers for the import file upload browser tests: starting a logged-in session on
/// the home page with the create dialog open, and driving the file upload plus interactive
/// confirmation through the dialog.
/// </summary>
internal static class ImportFileUploadBrowserSession
{
    /// <summary>
    /// Starts a logged-in session, navigates to the home page and opens the create dialog.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The application fixture.</param>
    /// <param name="publicBaseAddress">The effective public base address (including the path
    /// prefix for path-base deployments).</param>
    /// <returns>A task that resolves to the page object with the create dialog open.</returns>
    public static async Task<LoadingBarPageObject> StartAsync(
        PlaywrightBrowserFixture browserFixture,
        RezepteAppFixture appFixture,
        string publicBaseAddress)
    {
        var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(browserFixture, appFixture, publicBaseAddress);
        var page = pageObject.Page;
        await pageObject.GotoAsync("/");

        await OpenCreateDialogWithRetryAsync(page, "button[title='Neues Rezept anlegen']");

        return pageObject;
    }

    internal static async Task OpenCreateDialogWithRetryAsync(IPage page, string buttonSelector)
    {
        // The dialog-open button's @onclick handler only works once the interactive circuit
        // is attached; a click landing before that is dropped silently, so the click is
        // retried until the overlay renders (or the overall deadline expires).
        var overlay = page.Locator(".create-overlay");
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            try
            {
                await page.Locator(buttonSelector).ClickAsync(new LocatorClickOptions { Timeout = 3000 });
                await overlay.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5000 });
                break;
            }
            catch (Exception) when (DateTime.UtcNow < deadline)
            {
                // Retry until the interactive circuit is attached.
            }
        }
    }

    /// <summary>
    /// Uploads the given PNG bytes through the create dialog's file input and confirms the
    /// interactive import. The file selection is retried because the InputFile change event
    /// is dispatched over the interactive circuit and a selection landing before the circuit
    /// attaches is dropped.
    /// </summary>
    /// <param name="page">The page with the create dialog open.</param>
    /// <param name="pngBytes">The PNG file content.</param>
    /// <param name="fileName">The upload file name. Tests sharing one application database
    /// must use distinct names because the test plugin embeds the file name in the recipe
    /// title, which is how a test proves its own upload.</param>
    /// <returns>A task that represents the asynchronous upload and confirmation operation.</returns>
    public static async Task UploadPhotoAndConfirmAsync(IPage page, byte[] pngBytes, string fileName = ImportPhotoTestFiles.PhotoImportTestFileName)
    {
        var confirmOverlay = page.Locator(".confirm-overlay");
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            try
            {
                await page.Locator("#fileInput").SetInputFilesAsync(new FilePayload
                {
                    Name = fileName,
                    MimeType = "image/png",
                    Buffer = pngBytes
                }, new LocatorSetInputFilesOptions { Timeout = 3000 });
                await confirmOverlay.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5000 });
                break;
            }
            catch (Exception) when (DateTime.UtcNow < deadline)
            {
                // Retry until the interactive circuit is attached.
            }
        }

        // The deterministic confirmation prompt of the test plugin proves that the upload
        // bytes actually reached the plugin's interactive handler.
        await Microsoft.Playwright.Assertions.Expect(confirmOverlay)
            .ToContainTextAsync(PhotoImportTestHandler.ConfirmationPrompt, new LocatorAssertionsToContainTextOptions { Timeout = 10000 });

        await confirmOverlay.Locator("button.btn-primary").ClickAsync();

        // On success the dialog closes itself; the overlay disappears.
        await page.Locator(".create-overlay").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 30000 });
    }
}
