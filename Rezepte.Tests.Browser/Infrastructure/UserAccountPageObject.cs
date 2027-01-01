using Microsoft.Playwright;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Page object driving the Profile ("Profil"), Admin user management ("Benutzer") and Backup
/// ("Sicherung") settings panels, used by the account-related browser tests.
/// </summary>
public sealed class UserAccountPageObject : BrowserPageObjectBase
{
    private const string TraceFilePrefix = "UserAccount";
    private const string ProfileUsernameSelector = "#name";
    private const string NewUserUsernameSelector = ".card.p-2 input[placeholder='Benutzername']";
    private const string NewUserPasswordSelector = ".card.p-2 input[placeholder='Passwort']";
    private const string NewUserAdminCheckboxSelector = "#nuAdmin";
    private const string NewUserCreateButtonSelector = ".card.p-2 button:has-text('Anlegen')";
    private const string MessageSelector = ".alert-success, .alert-danger";
    private const string RestoreFileInputSelector = "#restoreFile";
    private const string RestoreButtonSelector = "button:has-text('Wiederherstellen')";

    // Clicks on the settings sidebar are dispatched through the Blazor Server interactive
    // circuit, which can still be connecting right after NavigateToSettingsAsync's navigation -
    // a click dispatched before it is ready is dropped silently (see RegisterTests's
    // CountCalendarEventsAsync for the same, independently discovered, issue). The click is
    // therefore retried until the target panel's marker element appears.
    private const int MenuClickRetryBudgetMilliseconds = 15000;
    private const int MenuClickRetryIntervalMilliseconds = 1000;

    // The profile and password-change forms are looked up by XPath, anchored on their card's
    // exact heading text, rather than by a plain "form" CSS index: MainLayout.razor renders two
    // more (unrelated) <form> elements - a navbar search form and a logout form - ahead of
    // these on every authenticated page, which silently shifted a naive index-based lookup by
    // two. A CSS ".card:has(h6:text-is('...')) form" selector was tried first but, in practice,
    // resolved across both cards at once instead of scoping to the matching one; XPath's
    // ancestor axis (the same style already used by RegisterTests's CountCalendarEventsAsync)
    // avoids both pitfalls.
    private const string ProfileCardHeading = "Profil";
    private const string PasswordCardHeading = "Passwort ändern";

    private UserAccountPageObject(IBrowser browser, IBrowserContext context, IPage page, string baseAddress)
        : base(browser, context, page, baseAddress, TraceFilePrefix)
    {
    }

    /// <summary>
    /// Creates a new browser context, starts tracing, and returns a configured page object.
    /// </summary>
    /// <param name="browser">The Playwright browser instance.</param>
    /// <param name="baseAddress">The base URL of the application under test.</param>
    /// <returns>A task that resolves to a new <see cref="UserAccountPageObject"/>.</returns>
    public static async Task<UserAccountPageObject> CreateAsync(IBrowser browser, string baseAddress)
    {
        var (context, page) = await CreateTracedPageAsync(browser);
        return new UserAccountPageObject(browser, context, page, baseAddress);
    }

    /// <summary>
    /// Navigates to Settings and opens the Profile ("Profil") panel.
    /// </summary>
    /// <returns>A task that represents the asynchronous navigation operation.</returns>
    public Task OpenProfilePanelAsync()
    {
        return OpenSettingsPanelAsync("Profil", ProfileUsernameSelector);
    }

    /// <summary>
    /// Navigates to Settings and opens the Users ("Benutzer") admin panel.
    /// </summary>
    /// <returns>A task that represents the asynchronous navigation operation.</returns>
    public Task OpenUsersPanelAsync()
    {
        return OpenSettingsPanelAsync("Benutzer", NewUserCreateButtonSelector);
    }

    /// <summary>
    /// Navigates to Settings and opens the Backup ("Sicherung") panel.
    /// </summary>
    /// <returns>A task that represents the asynchronous navigation operation.</returns>
    public Task OpenBackupPanelAsync()
    {
        return OpenSettingsPanelAsync("Sicherung", RestoreFileInputSelector);
    }

    /// <summary>
    /// Navigates to Settings and clicks the given sidebar menu item, retrying the click until the
    /// target panel's marker element appears (or the retry budget is exhausted) - a click
    /// dispatched before the interactive circuit has connected is otherwise dropped silently.
    /// </summary>
    /// <param name="menuItemText">The (localized) text of the sidebar menu item to click.</param>
    /// <param name="panelReadySelector">A selector that only appears once the target panel is rendered.</param>
    /// <returns>A task that represents the asynchronous navigation operation.</returns>
    private async Task OpenSettingsPanelAsync(string menuItemText, string panelReadySelector)
    {
        await NavigateToSettingsAsync();
        var deadline = DateTime.UtcNow.AddMilliseconds(MenuClickRetryBudgetMilliseconds);
        while (true)
        {
            await Page.Locator($".list-group-item:has-text('{menuItemText}')").First.ClickAsync();
            try
            {
                await Page.WaitForSelectorAsync(panelReadySelector, new PageWaitForSelectorOptions { Timeout = MenuClickRetryIntervalMilliseconds });
                return;
            }
            catch (TimeoutException)
            {
                if (DateTime.UtcNow >= deadline)
                {
                    throw;
                }
            }
        }
    }

    /// <summary>
    /// Determines whether the given settings menu item is visible in the sidebar.
    /// </summary>
    /// <param name="menuItemText">The (localized) text of the menu item.</param>
    /// <returns>A task that resolves to <c>true</c> when the item is visible.</returns>
    public Task<bool> HasSettingsMenuItemAsync(string menuItemText) => IsSettingsMenuItemVisibleAsync(menuItemText);

    /// <summary>
    /// Reads the current value of the profile username field.
    /// </summary>
    /// <returns>A task that resolves to the field's current value.</returns>
    public Task<string> ReadProfileUsernameAsync() => Page.Locator(ProfileUsernameSelector).InputValueAsync();

    /// <summary>
    /// Fills the profile username field, replacing any existing value.
    /// </summary>
    /// <param name="username">The username to enter.</param>
    /// <returns>A task that represents the asynchronous fill operation.</returns>
    public Task FillProfileUsernameAsync(string username) => Page.FillAsync(ProfileUsernameSelector, username);

    /// <summary>
    /// Submits the profile (username) form.
    /// </summary>
    /// <returns>A task that represents the asynchronous submit operation.</returns>
    public Task SubmitProfileFormAsync() => GetCardForm(ProfileCardHeading).Locator("button[type='submit']").ClickAsync();

    /// <summary>
    /// Fills the password-change form. Any field left <see langword="null"/> is not touched, so
    /// a partially empty submission can be exercised.
    /// </summary>
    /// <param name="currentPassword">The current password, or <see langword="null"/> to leave it untouched.</param>
    /// <param name="newPassword">The new password, or <see langword="null"/> to leave it untouched.</param>
    /// <param name="confirmPassword">The confirmation of the new password, or <see langword="null"/> to leave it untouched.</param>
    /// <returns>A task that represents the asynchronous fill operation.</returns>
    public async Task FillPasswordFormAsync(string? currentPassword = null, string? newPassword = null, string? confirmPassword = null)
    {
        var passwordInputs = GetCardForm(PasswordCardHeading).Locator("input[type='password']");
        if (currentPassword is not null)
        {
            await passwordInputs.Nth(0).FillAsync(currentPassword);
        }

        if (newPassword is not null)
        {
            await passwordInputs.Nth(1).FillAsync(newPassword);
        }

        if (confirmPassword is not null)
        {
            await passwordInputs.Nth(2).FillAsync(confirmPassword);
        }
    }

    /// <summary>
    /// Submits the password-change form.
    /// </summary>
    /// <returns>A task that represents the asynchronous submit operation.</returns>
    public Task SubmitPasswordFormAsync() => GetCardForm(PasswordCardHeading).Locator("button[type='submit']").ClickAsync();

    /// <summary>
    /// Locates the single <c>&lt;form&gt;</c> inside the settings card whose header has the
    /// given exact heading text, via XPath's ancestor axis - see the remarks on
    /// <see cref="ProfileCardHeading"/> for why this is used instead of a CSS selector.
    /// </summary>
    /// <param name="headingText">The exact (trimmed) text of the card's <c>&lt;h6&gt;</c> heading.</param>
    /// <returns>A locator for the card's form element.</returns>
    private ILocator GetCardForm(string headingText)
        => Page.Locator($"xpath=//h6[normalize-space()='{headingText}']/ancestor::div[contains(concat(' ', normalize-space(@class), ' '), ' card ')][1]//form");

    /// <summary>
    /// Reads the current status message shown above the profile/admin forms (a success or error
    /// alert), or <see langword="null"/> when no such message is currently shown.
    /// </summary>
    /// <returns>A task that resolves to the trimmed message text, or <see langword="null"/>.</returns>
    public async Task<string?> ReadMessageAsync()
    {
        var locator = Page.Locator(MessageSelector);
        if (await locator.CountAsync() == 0)
        {
            return null;
        }

        return (await locator.First.TextContentAsync())?.Trim();
    }

    /// <summary>
    /// Reads every validation message currently rendered on the page (from the
    /// <c>DataAnnotationsValidator</c>/<c>ValidationSummary</c>/<c>ValidationMessage</c> components).
    /// </summary>
    /// <returns>A task that resolves to the collected, trimmed, non-empty validation message texts.</returns>
    public async Task<IReadOnlyList<string>> ReadValidationMessagesAsync()
    {
        // AllTextContentsAsync reads every currently matched element in a single atomic call.
        // A CountAsync()-then-Nth(i) loop would race a concurrent Blazor re-render (e.g. the
        // other form's validation messages appearing/disappearing between the count and a later
        // index read), which can make a later Nth(i) wait indefinitely for an index that no
        // longer exists.
        var texts = await Page.Locator(".validation-message").AllTextContentsAsync();
        return texts.Select(text => text.Trim()).Where(text => text.Length > 0).ToList();
    }

    /// <summary>
    /// Fills the admin "+ Anlegen" new-user form. Any field left <see langword="null"/> is not
    /// touched, so a partially empty submission can be exercised.
    /// </summary>
    /// <param name="username">The username to enter, or <see langword="null"/> to leave it untouched.</param>
    /// <param name="password">The password to enter, or <see langword="null"/> to leave it untouched.</param>
    /// <param name="isAdmin">Whether the admin checkbox should end up checked.</param>
    /// <returns>A task that represents the asynchronous fill operation.</returns>
    public async Task FillNewUserFormAsync(string? username = null, string? password = null, bool isAdmin = false)
    {
        if (username is not null)
        {
            await Page.FillAsync(NewUserUsernameSelector, username);
        }

        if (password is not null)
        {
            await Page.FillAsync(NewUserPasswordSelector, password);
        }

        var isChecked = await Page.IsCheckedAsync(NewUserAdminCheckboxSelector);
        if (isChecked != isAdmin)
        {
            await Page.ClickAsync(NewUserAdminCheckboxSelector);
        }
    }

    /// <summary>
    /// Submits the admin "+ Anlegen" new-user form.
    /// </summary>
    /// <returns>A task that represents the asynchronous submit operation.</returns>
    public Task SubmitNewUserFormAsync() => Page.Locator(NewUserCreateButtonSelector).ClickAsync();

    /// <summary>
    /// Determines whether a user table row with the given username currently exists.
    /// </summary>
    /// <param name="username">The username to look for.</param>
    /// <returns>A task that resolves to <c>true</c> when a matching row exists.</returns>
    public async Task<bool> UserRowExistsAsync(string username) => await GetUserRow(username).CountAsync() > 0;

    /// <summary>
    /// Toggles the admin checkbox of the user table row with the given username.
    /// </summary>
    /// <param name="username">The username whose row should be toggled.</param>
    /// <returns>A task that represents the asynchronous toggle operation.</returns>
    public Task ToggleUserAdminCheckboxAsync(string username) => GetUserRow(username).Locator("input[type='checkbox']").ClickAsync();

    /// <summary>
    /// Reads the checked state of the admin checkbox of the user table row with the given username.
    /// </summary>
    /// <param name="username">The username whose row should be read.</param>
    /// <returns>A task that resolves to the checkbox's checked state.</returns>
    public Task<bool> IsUserAdminCheckedAsync(string username) => GetUserRow(username).Locator("input[type='checkbox']").IsCheckedAsync();

    /// <summary>
    /// Clicks the "Speichern" button of the user table row with the given username.
    /// </summary>
    /// <param name="username">The username whose row should be saved.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    public Task SaveUserRowAsync(string username) => GetUserRow(username).Locator("button:has-text('Speichern')").ClickAsync();

    /// <summary>
    /// Clicks the "Löschen" button of the user table row with the given username.
    /// </summary>
    /// <param name="username">The username whose row should be deleted.</param>
    /// <returns>A task that represents the asynchronous delete operation.</returns>
    public Task DeleteUserRowAsync(string username) => GetUserRow(username).Locator("button:has-text('Löschen')").ClickAsync();

    /// <summary>
    /// Reads every column header text of the admin user table, in column order - used to verify
    /// that no email column exists anywhere on the page.
    /// </summary>
    /// <returns>A task that resolves to the trimmed header texts.</returns>
    public async Task<IReadOnlyList<string>> ReadUserTableHeadersAsync()
    {
        var locator = Page.Locator("table thead th");
        var count = await locator.CountAsync();
        var headers = new List<string>();
        for (var i = 0; i < count; i++)
        {
            headers.Add((await locator.Nth(i).TextContentAsync())?.Trim() ?? string.Empty);
        }

        return headers;
    }

    /// <summary>
    /// Selects the given in-memory ZIP bytes as the restore file, subscribes to and accepts the
    /// native <c>confirm()</c> dialog, and clicks "Wiederherstellen". Must be called after
    /// <see cref="OpenBackupPanelAsync"/>.
    /// </summary>
    /// <param name="zipBytes">The ZIP archive bytes to upload.</param>
    /// <param name="fileName">The file name reported to the server.</param>
    /// <returns>A task that represents the asynchronous restore-trigger operation.</returns>
    public async Task StartRestoreAsync(byte[] zipBytes, string fileName = "legacy-export.zip")
    {
        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await Page.Locator(RestoreFileInputSelector).SetInputFilesAsync(new FilePayload
        {
            Name = fileName,
            MimeType = "application/zip",
            Buffer = zipBytes
        });
        await Page.Locator(RestoreButtonSelector).ClickAsync();
    }

    /// <summary>
    /// Polls the Backup panel's status text until a restore result (success or failure) appears.
    /// </summary>
    /// <param name="timeoutMilliseconds">The overall wait budget.</param>
    /// <returns>A task that resolves to the trimmed result text.</returns>
    public async Task<string> WaitForRestoreResultAsync(int timeoutMilliseconds = 60000)
    {
        var locator = Page.Locator("div.mt-2.text-muted:has-text('Wiederherstellung')");
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (DateTime.UtcNow < deadline)
        {
            if (await locator.CountAsync() > 0)
            {
                return (await locator.First.TextContentAsync())?.Trim() ?? string.Empty;
            }

            await Task.Delay(250);
        }

        throw new TimeoutException("The restore result message did not appear within the timeout.");
    }

    private ILocator GetUserRow(string username) => Page.Locator($"table tbody tr:has-text('{username}')");

    /// <summary>
    /// Creates a new user account through the admin API, using the bearer token of the user that
    /// is logged in on <paramref name="adminPage"/>. Used to create disposable per-test users
    /// without going through the public registration page, which is locked once any user exists.
    /// </summary>
    /// <param name="adminPage">A page on which an administrator is currently logged in.</param>
    /// <param name="baseAddress">The base URL of the application under test.</param>
    /// <param name="username">The username for the new account.</param>
    /// <param name="password">The password for the new account.</param>
    /// <param name="isAdmin">Whether the new account should be an administrator.</param>
    /// <returns>A task that represents the asynchronous creation operation.</returns>
    public static async Task CreateUserViaApiAsync(IPage adminPage, string baseAddress, string username, string password, bool isAdmin = false)
    {
        var token = await RecipeSeedHelper.GetSessionTokenAsync(adminPage, baseAddress);
        var response = await adminPage.Context.APIRequest.PostAsync($"{baseAddress}/api/admin/users", new APIRequestContextOptions
        {
            Headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
            DataObject = new { username, password, isAdmin }
        });

        if (!response.Ok)
        {
            throw new InvalidOperationException(
                $"Creating the user '{username}' via the admin API failed with status {response.Status}: {await response.TextAsync()}");
        }
    }
}
