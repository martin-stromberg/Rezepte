using FluentAssertions;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Browser tests for the Profile and Admin user management settings panels after email addresses
/// were removed from user accounts entirely.
/// </summary>
[Collection(BrowserTestCollection.Name)]
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public class UserAccountBrowserTests
{
    private const string OriginalPassword = "AccountTest!123";
    private const string NewPassword = "AccountTest!456";
    private const int WaitTimeoutMilliseconds = 10000;

    private readonly PlaywrightBrowserFixture _browserFixture;
    private readonly RezepteAppFixture _appFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAccountBrowserTests"/> class.
    /// </summary>
    /// <param name="browserFixture">The shared Playwright browser fixture.</param>
    /// <param name="appFixture">The shared application fixture.</param>
    public UserAccountBrowserTests(PlaywrightBrowserFixture browserFixture, RezepteAppFixture appFixture)
    {
        _browserFixture = browserFixture;
        _appFixture = appFixture;
    }

    /// <summary>
    /// E2E 3: saving a new username in the Profile panel shows the German success message and the
    /// new username persists across a page reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task SaveProfile_ShowsGermanSuccessAndPersists()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        var username = GenerateUniqueUsername();
        var newUsername = GenerateUniqueUsername();
        await CreateUserAsync(username, OriginalPassword);

        await using var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(username, OriginalPassword);
        await pageObject.OpenProfilePanelAsync();

        await pageObject.FillProfileUsernameAsync(newUsername);
        await pageObject.SubmitProfileFormAsync();

        (await WaitForMessageAsync(pageObject, "Profil gespeichert.")).Should().Be("Profil gespeichert.");

        await pageObject.Page.ReloadAsync();
        await pageObject.Page.WaitForSelectorAsync("#name", new Microsoft.Playwright.PageWaitForSelectorOptions { Timeout = WaitTimeoutMilliseconds });
        (await pageObject.ReadProfileUsernameAsync()).Should().Be(newUsername);
    }

    /// <summary>
    /// E2E 4: changing the password in the Profile panel shows the German success message, and the
    /// new password can be used to log in afterwards (the session itself ends on password change,
    /// which is pre-existing behavior).
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ChangePassword_ShowsGermanSuccess()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        var username = GenerateUniqueUsername();
        await CreateUserAsync(username, OriginalPassword);

        await using (var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress))
        {
            await pageObject.LoginAsync(username, OriginalPassword);
            await pageObject.OpenProfilePanelAsync();

            await pageObject.FillPasswordFormAsync(OriginalPassword, NewPassword, NewPassword);
            await pageObject.SubmitPasswordFormAsync();

            (await WaitForMessageAsync(pageObject, "Passwort geändert.")).Should().Be("Passwort geändert.");
        }

        // Changing the password ends the session, so a fresh context is used to prove the new
        // password actually works.
        await using var reloginPageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await reloginPageObject.LoginAsync(username, NewPassword);
    }

    /// <summary>
    /// E2E 5: submitting the Profile and password-change forms with invalid input shows the
    /// expected German validation messages.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ProfileForms_WithInvalidInput_ShowGermanValidation()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        var username = GenerateUniqueUsername();
        await CreateUserAsync(username, OriginalPassword);

        await using var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(username, OriginalPassword);
        await pageObject.OpenProfilePanelAsync();

        await pageObject.FillProfileUsernameAsync(string.Empty);
        await pageObject.SubmitProfileFormAsync();
        (await WaitForValidationMessageAsync(pageObject, "Bitte einen Benutzernamen eingeben."))
            .Should().BeTrue();

        // Waited for individually (rather than "at least 2 validation messages total"): the
        // profile form's own validation messages from the previous submission are still shown
        // (each EditForm keeps independent validation state), so a plain count check would be
        // satisfied by that stale state before the password form's messages ever appear.
        await pageObject.SubmitPasswordFormAsync();
        (await WaitForValidationMessageAsync(pageObject, "Bitte das aktuelle Passwort eingeben.")).Should().BeTrue();
        (await WaitForValidationMessageAsync(pageObject, "Bitte ein neues Passwort eingeben.")).Should().BeTrue();

        await pageObject.FillPasswordFormAsync(OriginalPassword, "123", "123");
        await pageObject.SubmitPasswordFormAsync();
        (await WaitForValidationMessageAsync(pageObject, "Das neue Passwort muss mindestens 6 Zeichen lang sein."))
            .Should().BeTrue();
    }

    /// <summary>
    /// E2E 6: the admin can create and delete a user through the Users panel, with German
    /// validation and success messages, without any email field anywhere on the page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task AdminCreatesAndDeletesUser_WithoutEmail()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        var username = GenerateUniqueUsername();

        await using var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await pageObject.OpenUsersPanelAsync();

        var headers = await pageObject.ReadUserTableHeadersAsync();
        headers.Should().NotContain(h => h.Contains("mail", StringComparison.OrdinalIgnoreCase));

        await pageObject.SubmitNewUserFormAsync();
        (await WaitForMessageAsync(pageObject, "Bitte einen Benutzernamen eingeben.")).Should().Be("Bitte einen Benutzernamen eingeben.");
        (await pageObject.UserRowExistsAsync(username)).Should().BeFalse();

        await pageObject.FillNewUserFormAsync(username: username);
        await pageObject.SubmitNewUserFormAsync();
        (await WaitForMessageAsync(pageObject, "Bitte ein Passwort eingeben.")).Should().Be("Bitte ein Passwort eingeben.");
        (await pageObject.UserRowExistsAsync(username)).Should().BeFalse();

        await pageObject.FillNewUserFormAsync(password: OriginalPassword);
        await pageObject.SubmitNewUserFormAsync();
        (await WaitForMessageAsync(pageObject, "Benutzer angelegt.")).Should().Be("Benutzer angelegt.");
        (await pageObject.UserRowExistsAsync(username)).Should().BeTrue();

        await using (var newUserPageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress))
        {
            await newUserPageObject.LoginAsync(username, OriginalPassword);
        }

        await pageObject.DeleteUserRowAsync(username);
        (await WaitForMessageAsync(pageObject, "Benutzer gelöscht.")).Should().Be("Benutzer gelöscht.");
        (await pageObject.UserRowExistsAsync(username)).Should().BeFalse();
    }

    /// <summary>
    /// E2E 7: the admin can promote a user to admin through the Users panel, the German success
    /// message appears, the change persists across a reload, and the promoted user immediately
    /// sees the admin-only Backup settings menu item.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task AdminChangesUserRole_ShowsGermanSuccessAndPersists()
    {
        Assert.SkipUnless(_browserFixture.BrowsersAvailable, _browserFixture.UnavailableReason ?? "Playwright Chromium browser is not installed.");
        Assert.SkipUnless(_appFixture.ApplicationAvailable, _appFixture.ApplicationUnavailableSkipReason);

        var username = GenerateUniqueUsername();

        await using var pageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await pageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);

        await UserAccountPageObject.CreateUserViaApiAsync(pageObject.Page, _appFixture.BaseAddress, username, OriginalPassword);

        await pageObject.OpenUsersPanelAsync();
        (await pageObject.IsUserAdminCheckedAsync(username)).Should().BeFalse();

        await pageObject.ToggleUserAdminCheckboxAsync(username);
        await pageObject.SaveUserRowAsync(username);
        (await WaitForMessageAsync(pageObject, "Benutzer gespeichert.")).Should().Be("Benutzer gespeichert.");

        // A fresh navigation to the Users panel (rather than ReloadAsync, which would keep the
        // currently selected panel without re-fetching) proves the change was actually persisted,
        // not just reflected in client-side state.
        await pageObject.OpenUsersPanelAsync();
        (await pageObject.IsUserAdminCheckedAsync(username)).Should().BeTrue();

        await using var promotedUserPageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await promotedUserPageObject.LoginAsync(username, OriginalPassword);
        await promotedUserPageObject.NavigateToSettingsAsync();
        (await promotedUserPageObject.HasSettingsMenuItemAsync("Sicherung")).Should().BeTrue();
    }

    private async Task CreateUserAsync(string username, string password)
    {
        await using var adminPageObject = await UserAccountPageObject.CreateAsync(_browserFixture.Browser!, _appFixture.BaseAddress);
        await adminPageObject.LoginAsync(RezepteAppFixture.TestUsername, RezepteAppFixture.TestPassword);
        await UserAccountPageObject.CreateUserViaApiAsync(adminPageObject.Page, _appFixture.BaseAddress, username, password);
    }

    private static string GenerateUniqueUsername()
    {
        // The username validator only accepts 3-20 characters, so the unique suffix is
        // truncated to fit (4 + 16 = 20 characters, still collision-safe for test runs).
        return $"e2e_{Guid.NewGuid():N}"[..20];
    }

    /// <summary>
    /// Polls the status message until it equals <paramref name="expectedText"/> or the timeout
    /// elapses, then returns whatever was last observed. Waiting for the exact expected text
    /// (rather than "any non-null message") avoids a race where a previous submission's message
    /// is still rendered at the moment of the first read, which would otherwise be mistaken for
    /// the new submission's result.
    /// </summary>
    /// <param name="pageObject">The page object whose status message is polled.</param>
    /// <param name="expectedText">The message text to wait for.</param>
    /// <param name="timeoutMilliseconds">The overall wait budget.</param>
    /// <returns>A task that resolves to the last observed message text, or <see langword="null"/>.</returns>
    private static async Task<string?> WaitForMessageAsync(UserAccountPageObject pageObject, string expectedText, int timeoutMilliseconds = WaitTimeoutMilliseconds)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        string? last = null;
        while (DateTime.UtcNow < deadline)
        {
            last = await pageObject.ReadMessageAsync();
            if (last == expectedText)
            {
                return last;
            }

            await Task.Delay(200);
        }

        return last;
    }

    private static async Task<bool> WaitForValidationMessageAsync(UserAccountPageObject pageObject, string expectedText, int timeoutMilliseconds = WaitTimeoutMilliseconds)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (DateTime.UtcNow < deadline)
        {
            var messages = await pageObject.ReadValidationMessagesAsync();
            if (messages.Contains(expectedText))
            {
                return true;
            }

            await Task.Delay(200);
        }

        return false;
    }

}
