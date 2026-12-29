using System.Net;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Components.Settings;
using Rezepte.Web.ViewModels;
using Xunit;

namespace Rezepte.Tests.Components.Settings;

/// <summary>
/// bUnit tests for <see cref="UserProfile"/>: the profile form must save without an e-mail field
/// and show localized (German) success and validation messages.
/// </summary>
public sealed class UserProfileTests : IDisposable
{
    private const string ProfileJsonWithoutEmail = "{\"id\":\"user-1\",\"username\":\"alice\"}";

    private readonly BunitContext _context = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UserProfileTests"/> class.
    /// </summary>
    public UserProfileTests()
    {
        _context.Services.AddLogging();
        _context.Services.AddLocalization();
        _context.Services.AddScoped<UserProfileViewModel>();
        _context.AddAuthorization().SetAuthorized("alice");
    }

    /// <summary>
    /// Submitting the profile form saves successfully for an account that has no e-mail address,
    /// sending exactly one PUT request. This is the reproducing regression test: before the fix,
    /// the client-side DataAnnotations validation on the (now removed) Email field blocked the
    /// form from submitting at all.
    /// </summary>
    [Fact]
    public void Submit_ShouldSaveProfile_WhenAccountHasNoEmail()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.Find("button.btn-primary[type='submit']").Click();

        cut.WaitForAssertion(() => factory.Requests.Should().HaveCount(2));
        factory.Requests[1].Method.Should().Be(HttpMethod.Put);
    }

    /// <summary>
    /// Saving the profile shows the localized (German) success message.
    /// </summary>
    [Fact]
    public void Submit_ShouldShowLocalizedSuccessMessage()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.Find("button.btn-primary[type='submit']").Click();

        cut.WaitForAssertion(() => cut.Find(".alert-success"));
        cut.Find(".alert-success").TextContent.Should().Be("Profil gespeichert.");
    }

    /// <summary>
    /// Changing the password shows the localized (German) success message.
    /// </summary>
    [Fact]
    public void ChangePassword_ShouldShowLocalizedSuccessMessage()
    {
        var factory = new ApiClientTestFactory(request => request.RequestUri!.AbsolutePath.Contains("change-password", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.OK)
            : ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.FindAll("input[type='password']")[0].Change("old-secret");
        cut.FindAll("input[type='password']")[1].Change("new-secret1");
        cut.FindAll("input[type='password']")[2].Change("new-secret1");
        cut.Find("button.btn-outline-primary[type='submit']").Click();

        cut.WaitForAssertion(() => cut.Find(".alert-success"));
        cut.Find(".alert-success").TextContent.Should().Be("Passwort geändert.");
    }

    /// <summary>
    /// A failed password change shows its message inside the password card (<c>#password-message</c>),
    /// not inside the profile card, so it stays next to the form that triggered it instead of only
    /// appearing in a page-wide banner above both cards (regression test for the finding that on
    /// narrow screens a global banner above both stacked cards was scrolled out of view).
    /// </summary>
    [Fact]
    public void ChangePassword_ShouldShowErrorMessageInPasswordCard_NotProfileCard()
    {
        var factory = new ApiClientTestFactory(request => request.RequestUri!.AbsolutePath.Contains("change-password", StringComparison.Ordinal)
            ? ApiClientTestFactory.Error(HttpStatusCode.BadRequest, "The current password is incorrect.")
            : ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.FindAll("input[type='password']")[0].Change("wrong-secret");
        cut.FindAll("input[type='password']")[1].Change("new-secret1");
        cut.FindAll("input[type='password']")[2].Change("new-secret1");
        cut.Find("button.btn-outline-primary[type='submit']").Click();

        cut.WaitForAssertion(() => cut.Find("#password-message"));
        cut.Find("#password-message").TextContent.Should().Be("Das aktuelle Passwort ist nicht korrekt.");
        cut.FindAll("#profile-message").Should().BeEmpty();
    }

    /// <summary>
    /// A successful profile save shows its message inside the profile card (<c>#profile-message</c>),
    /// not inside the password card.
    /// </summary>
    [Fact]
    public void Submit_ShouldShowSuccessMessageInProfileCard_NotPasswordCard()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.Find("button.btn-primary[type='submit']").Click();

        cut.WaitForAssertion(() => cut.Find("#profile-message"));
        cut.Find("#profile-message").TextContent.Should().Be("Profil gespeichert.");
        cut.FindAll("#password-message").Should().BeEmpty();
    }

    /// <summary>
    /// Submitting with an empty username, and the password form with empty or too short fields,
    /// shows German validation messages without sending a request.
    /// </summary>
    [Fact]
    public void Submit_ShouldShowLocalizedValidationMessages()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.Find("#name").Change(string.Empty);
        cut.Find("button.btn-primary[type='submit']").Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Bitte einen Benutzernamen eingeben."));

        cut.FindAll("input[type='password']")[1].Change("short");
        cut.Find("button.btn-outline-primary[type='submit']").Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Bitte das aktuelle Passwort eingeben."));
        cut.Markup.Should().Contain("Das neue Passwort muss mindestens 6 Zeichen lang sein.");
        cut.Markup.Should().Contain("Bitte das neue Passwort bestätigen.");

        factory.Requests.Where(r => r.Method == HttpMethod.Put || r.Method == HttpMethod.Post).Should().BeEmpty();
    }

    /// <summary>
    /// Submitting the password form with an empty new-password field (rather than a short-but-not-empty
    /// one, which only exercises <c>NewPasswordTooShort</c>) shows the German "required" validation
    /// message without sending a request.
    /// </summary>
    [Fact]
    public void Submit_ShouldShowLocalizedValidationMessage_WhenNewPasswordIsEmpty()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.Find("button.btn-outline-primary[type='submit']").Click();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Bitte ein neues Passwort eingeben."));
        factory.Requests.Where(r => r.Method == HttpMethod.Put || r.Method == HttpMethod.Post).Should().BeEmpty();
    }

    /// <summary>
    /// Neither an e-mail input field nor the word "E-Mail" is rendered anywhere on the page.
    /// </summary>
    [Fact]
    public void Render_ShouldNotContainEmailField()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJsonWithoutEmail));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserProfile>();
        cut.WaitForAssertion(() => cut.Find("#name"));

        cut.FindAll("#Email").Should().BeEmpty();
        cut.Markup.Should().NotContain("E-Mail");
    }

    /// <summary>
    /// Disposes the bUnit test context.
    /// </summary>
    public void Dispose()
    {
        _context.Dispose();
    }
}
