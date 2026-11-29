using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Smoke tests that cover the components touched by the BL0010/BL0012/BL0013/BL0016 analyzer cleanup.
/// Each test exercises one affected page or dialog end to end so that a regression introduced by the
/// cleanup (removed <c>StateHasChanged</c> calls, cascading authentication state, guarded JS interop)
/// is caught by the browser test suite.
/// </summary>
[Collection(BrowserTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class BlazorCleanupSmokeTests
{
    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly RezepteAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="BlazorCleanupSmokeTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared application fixture.</param>
    public BlazorCleanupSmokeTests(PlaywrightBrowserFixture browserFixture, RezepteAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;
    }

    /// <summary>
    /// Verifies that selecting a photo on the recipe page opens the image cropper and that saving the
    /// cropped image uploads it and displays it on the recipe (covers the BL0010/BL0016 cleanup of the
    /// typed <c>uploadCroppedBlob</c> interop call).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RecipePage_ImageUpload_ViaImageCropper_ShowsImage()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var recipeId = (await RecipeSeedHelper.SeedRecipesWithIdsAsync(
            page, _appFixture.BaseAddress, $"Image upload {Guid.NewGuid():N}")).Single();
        await pageObject.GotoAsync($"/recipes/{recipeId}");

        await page.Locator("#FotoUpload").SetInputFilesAsync(new FilePayload
        {
            Name = "smoke.png",
            MimeType = "image/png",
            Buffer = CreatePng(64, 64)
        });

        var backdrop = page.Locator(".image-cropper-backdrop");
        var content = page.Locator(".image-cropper-content");
        await content.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        var saveButton = content.Locator("button.btn-primary");
        // The save button stays disabled until cropper.js has initialized on the loaded image.
        await Expect(saveButton).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = 30000 });
        await AssertDialogContentInViewportAsync(page, content, content.Locator("img"));
        await SaveScreenshotAsync(page, "image-cropper");

        await saveButton.ClickAsync();
        await backdrop.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 30000 });

        var recipeImage = page.Locator("img.img-fluid");
        await recipeImage.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await SaveScreenshotAsync(page, "image-uploaded");
    }

    /// <summary>
    /// Verifies that the schedule-event dialog opens from the recipe page and renders its content
    /// inside the dialog bounds (covers the BL0012 cleanup on <c>RecipePage</c> and the BL0013 cleanup
    /// on <c>CalendarEventDialog</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RecipePage_ScheduleDialog_Opens_AndRenders()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var recipeId = (await RecipeSeedHelper.SeedRecipesWithIdsAsync(
            page, _appFixture.BaseAddress, $"Schedule {Guid.NewGuid():N}")).Single();
        await pageObject.GotoAsync($"/recipes/{recipeId}");

        await page.Locator("button.btn-success", new PageLocatorOptions { HasText = "Termin planen" }).ClickAsync();

        var container = page.Locator(".calendar-dialog-container");
        await container.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await AssertDialogContentInViewportAsync(page, container, page.Locator(".calendar-dialog-container > .card"));
        await SaveScreenshotAsync(page, "schedule-dialog");
    }

    /// <summary>
    /// Verifies that the cookbook page renders the hidden import file input
    /// (<c>#cookbookImportFile</c>) and that clicking it opens the browser file chooser. This asserts
    /// DOM behavior of the <c>InputFile</c> element only: no C# method triggers the input (the former
    /// <c>TriggerImportFile</c> was removed as dead code), so the test invokes the equivalent
    /// JavaScript expression directly. Selecting a file would still run <c>OnImportInputFile</c>
    /// through Blazor's <c>InputFile</c> change handling.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CookbookPage_HiddenImportFileInput_OpensFileChooser()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var cookbookId = await CreateCookbookAsync(page, $"Import smoke {Guid.NewGuid():N}");
        await pageObject.GotoAsync($"/cookbooks/{cookbookId}");

        await page.Locator("#cookbookImportFile").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached, Timeout = 20000 });

        var fileChooser = await page.RunAndWaitForFileChooserAsync(async () =>
        {
            await page.EvaluateAsync("document.getElementById('cookbookImportFile').click()");
        }, new PageRunAndWaitForFileChooserOptions { Timeout = 20000 });

        fileChooser.Should().NotBeNull();
        fileChooser.Element.Should().NotBeNull();
        await SaveScreenshotAsync(page, "import-file-picker");
    }

    /// <summary>
    /// Verifies that the settings page renders its authentication-dependent menu and that the
    /// auth-dependent components (AI settings, export and the admin-only backup section) render their
    /// content (covers the BL0013 cleanup on <c>AiSettings</c>, <c>ExportData</c> and
    /// <c>BackupRestore</c>; the backup menu entry itself only appears for admins).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task SettingsPages_Render_WithAuthDependentContent()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        await pageObject.GotoAsync("/settings");
        await page.Locator(".list-group-item").First.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        await page.Locator(".list-group-item", new PageLocatorOptions { HasText = "Einstellungen" }).ClickAsync();
        await page.Locator("h6", new PageLocatorOptions { HasText = "Nutzung von KI" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        await page.Locator(".list-group-item", new PageLocatorOptions { HasText = "Datenexport" }).ClickAsync();
        // The card header also renders the selected item title, so scope to the component body.
        await page.Locator(".card-body h5", new PageLocatorOptions { HasText = "Datenexport" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        // The backup entry only exists when the cascading auth state resolved the user as admin.
        var backupMenuItem = page.Locator(".list-group-item", new PageLocatorOptions { HasText = "Sicherung" });
        await backupMenuItem.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await backupMenuItem.ClickAsync();
        await page.Locator(".card-body h5", new PageLocatorOptions { HasText = "Sicherung (Admin)" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        await SaveScreenshotAsync(page, "settings");
    }

    /// <summary>
    /// Verifies that the create-recipe dialog opens from the cookbook page and that its photo file
    /// input accepts a file and starts the import feedback flow (covers the BL0012 cleanup on
    /// <c>CreateRecipeDialog</c> and <c>CookbookPage</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CreateRecipeDialog_Opens_AndPhotoInputWorks()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var cookbookId = await CreateCookbookAsync(page, $"Create smoke {Guid.NewGuid():N}");
        await pageObject.GotoAsync($"/cookbooks/{cookbookId}");

        await page.Locator("button[title='Rezept hinzufügen']").ClickAsync();

        var menu = page.Locator(".create-menu");
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await AssertDialogContentInViewportAsync(page, menu, menu.Locator(".card-body"));

        await page.Locator("#fileInput").SetInputFilesAsync(new FilePayload
        {
            Name = "smoke.png",
            MimeType = "image/png",
            Buffer = CreatePng(64, 64)
        });

        // OnFileChange immediately sets a status message ("Lade Datei..."); the follow-up import
        // session result is intentionally not asserted - it depends on the deployed import plugins.
        var message = menu.Locator(".mt-2.text-muted.small");
        await message.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        (await message.TextContentAsync()).Should().NotBeNullOrWhiteSpace();
        await SaveScreenshotAsync(page, "create-recipe-dialog");
    }

    /// <summary>
    /// Verifies that the shopping list page renders for the logged-in user (covers the BL0013 cleanup
    /// on <c>ShoppingList</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ShoppingListPage_Renders_ForSeedUser()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        await pageObject.GotoAsync("/shopping-list");
        await page.Locator("h2", new PageLocatorOptions { HasText = "Einkaufsliste" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await SaveScreenshotAsync(page, "shopping-list");
    }

    /// <summary>
    /// Verifies that the cookbooks page renders and that creating a cookbook adds it to the grid
    /// (covers the BL0012 cleanup on <c>Cookbooks</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task CookbooksPage_Renders_AndCreateAddsCookbook()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        await pageObject.GotoAsync("/cookbooks");
        var name = $"Smoke {Guid.NewGuid():N}"[..11];

        await page.Locator(".card input.form-control").First.FillAsync(name);
        await page.Locator("button.btn-primary", new PageLocatorOptions { HasText = "Anlegen" }).ClickAsync();

        await page.Locator(".cookbook-grid").Locator("a.cookbook-card", new LocatorLocatorOptions { HasText = name })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await SaveScreenshotAsync(page, "cookbooks");
    }

    /// <summary>
    /// Verifies that the recipe edit page renders for a seeded recipe with the title loaded into the
    /// form (covers the BL0012/BL0013/BL0016 cleanup on <c>RecipeEdit</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RecipeEditPage_Renders_ForSeededRecipe()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var title = $"Edit {Guid.NewGuid():N}";
        var recipeId = (await RecipeSeedHelper.SeedRecipesWithIdsAsync(page, _appFixture.BaseAddress, title)).Single();
        await pageObject.GotoAsync($"/recipes/{recipeId}/edit");

        var titleInput = page.Locator("input.form-control").First;
        await titleInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        (await titleInput.InputValueAsync()).Should().Be(title);
        await SaveScreenshotAsync(page, "recipe-edit");
    }

    /// <summary>
    /// Verifies that the add-to-shopping-list dialog opens from the recipe page and renders its
    /// content inside the modal bounds; a seeded recipe without ingredients shows the documented empty
    /// state (covers the BL0012/BL0013 cleanup on <c>RecipePage</c> and
    /// <c>AddRecipeToShoppingListDialog</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RecipePage_AddToShoppingListDialog_Opens_AndRenders()
    {
        await using var pageObject = await LoadingBarBrowserSession.StartLoggedInSessionAsync(_browserFixture, _appFixture);
        var page = pageObject.Page;

        var recipeId = (await RecipeSeedHelper.SeedRecipesWithIdsAsync(
            page, _appFixture.BaseAddress, $"Shopping list {Guid.NewGuid():N}")).Single();
        await pageObject.GotoAsync($"/recipes/{recipeId}");

        var openButton = page.Locator("button[title='Zutaten zur Einkaufsliste']");
        await openButton.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });
        await openButton.ClickAsync();

        var dialog = page.Locator(".modal.d-block");
        var content = dialog.Locator(".modal-content");
        await content.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 20000 });

        (await content.Locator(".modal-title").TextContentAsync()).Should().Contain("Zutaten übernehmen");
        await content.Locator(".alert-info", new LocatorLocatorOptions { HasText = "keine Zutaten" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10000 });

        await AssertDialogContentInViewportAsync(page, content, content.Locator(".modal-header"));
        await SaveScreenshotAsync(page, "shopping-list-dialog");
    }

    /// <summary>
    /// Creates a cookbook for the logged-in test user through the real application API and returns its id.
    /// </summary>
    /// <param name="page">The logged-in page; its browser context cookies authenticate the API calls.</param>
    /// <param name="name">The cookbook name.</param>
    /// <returns>A task that resolves to the id of the created cookbook.</returns>
    private async Task<string> CreateCookbookAsync(IPage page, string name)
    {
        var token = await RecipeSeedHelper.GetSessionTokenAsync(page, _appFixture.BaseAddress);
        var response = await page.Context.APIRequest.PostAsync(
            $"{_appFixture.BaseAddress}/api/cookbooks",
            new APIRequestContextOptions
            {
                Headers = new Dictionary<string, string>
                {
                    ["Authorization"] = $"Bearer {token}"
                },
                DataObject = new { name, description = (string?)null }
            });

        if (!response.Ok)
        {
            throw new InvalidOperationException(
                $"Creating the cookbook '{name}' failed with status {response.Status}: {await response.TextAsync()}");
        }

        using var document = JsonDocument.Parse(await response.TextAsync());
        if (document.RootElement.TryGetProperty("id", out var idElement)
            || document.RootElement.TryGetProperty("Id", out idElement))
        {
            return idElement.GetString()
                ?? throw new InvalidOperationException($"The create response for cookbook '{name}' contained a null id.");
        }

        throw new InvalidOperationException($"The create response for cookbook '{name}' did not contain an id.");
    }

    /// <summary>
    /// Asserts that the bounding box of the inner dialog box lies fully inside the page viewport and
    /// that the content element sits inside that box (with a small tolerance for borders and shadows).
    /// The outer overlay/backdrop elements are intentionally not compared: they are
    /// <c>position: fixed; inset: 0</c>, so their bounding box always equals the whole viewport and
    /// any containment check against them would be vacuous.
    /// </summary>
    /// <param name="page">The page whose viewport bounds are asserted.</param>
    /// <param name="dialogBox">The inner dialog box locator (not the fullscreen overlay).</param>
    /// <param name="content">A content locator rendered inside the dialog box.</param>
    /// <returns>A task that represents the asynchronous assertion operation.</returns>
    private static async Task AssertDialogContentInViewportAsync(IPage page, ILocator dialogBox, ILocator content)
    {
        const float tolerance = 4f;
        var viewport = page.ViewportSize;
        var dialogRect = await dialogBox.BoundingBoxAsync();
        var contentRect = await content.BoundingBoxAsync();

        viewport.Should().NotBeNull("the browser context must run with a fixed viewport");
        dialogRect.Should().NotBeNull("the dialog box element must be rendered");
        contentRect.Should().NotBeNull("the content element must be rendered");

        dialogRect!.X.Should().BeGreaterThanOrEqualTo(0 - tolerance, "the dialog box must not extend past the left viewport edge");
        dialogRect.Y.Should().BeGreaterThanOrEqualTo(0 - tolerance, "the dialog box must not extend past the top viewport edge");
        (dialogRect.X + dialogRect.Width).Should().BeLessThanOrEqualTo(viewport!.Width + tolerance, "the dialog box must not extend past the right viewport edge");
        (dialogRect.Y + dialogRect.Height).Should().BeLessThanOrEqualTo(viewport.Height + tolerance, "the dialog box must not extend past the bottom viewport edge");

        // Horizontally the content must stay inside the dialog box. Vertically it must overlap the
        // box - scrollable content may legitimately be taller than the visible dialog box.
        contentRect!.X.Should().BeGreaterThanOrEqualTo(dialogRect.X - tolerance, "the content must not extend past the dialog box's left edge");
        (contentRect.X + contentRect.Width).Should().BeLessThanOrEqualTo(dialogRect.X + dialogRect.Width + tolerance, "the content must not extend past the dialog box's right edge");
        (contentRect.Y + contentRect.Height).Should().BeGreaterThan(dialogRect.Y - tolerance, "the content must overlap the dialog box");
        contentRect.Y.Should().BeLessThan(dialogRect.Y + dialogRect.Height + tolerance, "the content must overlap the dialog box");
    }

    /// <summary>
    /// Saves a full-page screenshot into the playwright-traces directory.
    /// </summary>
    /// <param name="page">The page to capture.</param>
    /// <param name="name">The scenario name used as file name prefix.</param>
    /// <returns>A task that represents the asynchronous screenshot operation.</returns>
    private static async Task SaveScreenshotAsync(IPage page, string name)
    {
        var fileName = $"BlazorCleanup-{name}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.png";
        var path = Path.Combine(PlaywrightTraces.GetTraceDirectory(), fileName);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
    }

    /// <summary>
    /// Creates a minimal valid RGB PNG image of the given size without depending on an image library.
    /// </summary>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="height">The image height in pixels.</param>
    /// <returns>The PNG file bytes.</returns>
    private static byte[] CreatePng(int width, int height)
    {
        var raw = new byte[height * ((width * 3) + 1)];
        for (var y = 0; y < height; y++)
        {
            var rowOffset = y * ((width * 3) + 1);
            raw[rowOffset] = 0; // filter type: none
            for (var x = 0; x < width; x++)
            {
                var pixelOffset = rowOffset + 1 + (x * 3);
                raw[pixelOffset] = 0x33;
                raw[pixelOffset + 1] = 0x77;
                raw[pixelOffset + 2] = 0xBB;
            }
        }

        byte[] idat;
        using (var compressed = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compressed, CompressionMode.Compress, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }

            idat = compressed.ToArray();
        }

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 2;  // color type: truecolor RGB
        ihdr[10] = 0; // compression method
        ihdr[11] = 0; // filter method
        ihdr[12] = 0; // interlace method

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        WritePngChunk(png, "IHDR", ihdr);
        WritePngChunk(png, "IDAT", idat);
        WritePngChunk(png, "IEND", []);
        return png.ToArray();
    }

    /// <summary>
    /// Writes a PNG chunk (length, type, data, CRC32) to the stream.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="type">The four-character chunk type.</param>
    /// <param name="data">The chunk data.</param>
    private static void WritePngChunk(Stream stream, string type, byte[] data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);

        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typeBytes, data));
        stream.Write(crc);
    }

    /// <summary>
    /// Computes the CRC32 checksum over the chunk type followed by the chunk data.
    /// </summary>
    /// <param name="type">The chunk type bytes.</param>
    /// <param name="data">The chunk data bytes.</param>
    /// <returns>The CRC32 checksum.</returns>
    private static uint Crc32(byte[] type, byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (var b in type.Concat(data))
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        return ~crc;
    }
}
