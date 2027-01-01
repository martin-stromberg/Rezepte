using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.ViewModels;
using Xunit;

namespace Rezepte.Tests.ViewModels;

/// <summary>
/// Class representing the user profile view model tests.
/// </summary>
public class UserProfileViewModelTests
{
    private const string ProfileJson = "{\"id\":\"user-1\",\"username\":\"alice\"}";

    private static (UserProfileViewModel Sut, ApiClientTestFactory Factory, List<string> Notifications) CreateSut(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        var factory = new ApiClientTestFactory(responseFactory);
        var sut = new UserProfileViewModel(factory.Create(), NullLogger<UserProfileViewModel>.Instance, LocalizerTestFactory.Create());
        var notifications = new List<string>();
        sut.OnChange += () => notifications.Add(sut.Message ?? string.Empty);
        return (sut, factory, notifications);
    }

    /// <summary>
    /// Load async should populate profile.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldPopulateProfile()
    {
        var (sut, _, notifications) = CreateSut(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, ProfileJson));
        var profileInstance = sut.Profile;

        await sut.LoadAsync();

        sut.IsLoading.Should().BeFalse();
        sut.IsError.Should().BeFalse();
        sut.Message.Should().BeNull();
        sut.Profile.Should().BeSameAs(profileInstance);
        sut.Profile.Id.Should().Be("user-1");
        sut.Profile.Username.Should().Be("alice");
        notifications.Should().NotBeEmpty();
    }

    /// <summary>
    /// Load async should report unauthorized.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldReportUnauthorized()
    {
        var (sut, _, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await sut.LoadAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Nicht angemeldet.");
        sut.IsLoading.Should().BeFalse();
    }

    /// <summary>
    /// Load async should fall back to generic message for server problem details.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldFallBackToGenericMessageForServerProblemDetails()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(HttpStatusCode.BadRequest, "Server sagt nein."));

        await sut.LoadAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Profil konnte nicht geladen werden.");
    }

    /// <summary>
    /// Load async should fall back to generic message without server message.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldFallBackToGenericMessageWithoutServerMessage()
    {
        var (sut, _, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await sut.LoadAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Profil konnte nicht geladen werden.");
    }

    /// <summary>
    /// Load async should report missing user for empty payload.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldReportMissingUserForEmptyPayload()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "null"));

        await sut.LoadAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Benutzer nicht gefunden.");
    }

    /// <summary>
    /// Load async should handle transport failures.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldHandleTransportFailures()
    {
        var (sut, _, _) = CreateSut(_ => throw new HttpRequestException("offline"));

        await sut.LoadAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Profil konnte nicht geladen werden.");
        sut.IsLoading.Should().BeFalse();
    }

    /// <summary>
    /// Save profile async should trim input and apply server response.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldTrimInputAndApplyServerResponse()
    {
        var (sut, factory, _) = CreateSut(_ => ApiClientTestFactory.Json(
            HttpStatusCode.OK,
            "{\"id\":\"user-1\",\"username\":\"bob\"}"));
        sut.Profile.Username = "  bob  ";

        await sut.SaveProfileAsync();

        sut.IsBusy.Should().BeFalse();
        sut.IsError.Should().BeFalse();
        sut.Message.Should().Be("Profil gespeichert.");
        sut.Profile.Username.Should().Be("bob");
        factory.Requests.Should().ContainSingle();
        factory.Requests[0].Method.Should().Be(HttpMethod.Put);
        factory.Requests[0].RequestUri!.AbsolutePath.Should().Be("/api/users/me");
    }

    /// <summary>
    /// Save profile async should report the same not-signed-in message as <c>LoadAsync</c> when
    /// the auth cookie is still valid client-side but the server already invalidated the session
    /// (e.g. right after a password change), instead of the generic save-failed fallback.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldReportUnauthorized()
    {
        var (sut, _, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await sut.SaveProfileAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Nicht angemeldet.");
    }

    /// <summary>
    /// Save profile async should attribute its message to the profile card, so the Razor component
    /// renders it there rather than in the password card.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldSetMessageTargetToProfile()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Json(
            HttpStatusCode.OK,
            "{\"id\":\"user-1\",\"username\":\"bob\"}"));

        await sut.SaveProfileAsync();

        sut.ActiveMessageTarget.Should().Be(UserProfileViewModel.MessageTarget.Profile);
    }

    /// <summary>
    /// Save profile async should report server error.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldReportServerError()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(HttpStatusCode.Conflict, "Name belegt."));

        await sut.SaveProfileAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Profil konnte nicht gespeichert werden.");
    }

    /// <summary>
    /// Save profile async should report the specific localized text for a known server message
    /// (username already taken) instead of the generic save-failed fallback.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldReportUsernameTaken_ForKnownServerMessage()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(HttpStatusCode.Conflict, "The username is already taken."));

        await sut.SaveProfileAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Der Benutzername ist bereits vergeben.");
    }

    /// <summary>
    /// Save profile async should report the specific localized text for a known username-validator
    /// message (invalid characters) instead of the generic save-failed fallback.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldReportUsernameCharactersInvalid_ForKnownServerMessage()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(
            HttpStatusCode.BadRequest,
            "The username may only contain letters, numbers, underscores, and hyphens."));

        await sut.SaveProfileAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Der Benutzername darf nur die Buchstaben A–Z (keine Umlaute, kein ß), Zahlen, Unterstriche und Bindestriche enthalten.");
    }

    /// <summary>
    /// Save profile async should handle transport failures.
    /// </summary>
    [Fact]
    public async Task SaveProfileAsync_ShouldHandleTransportFailures()
    {
        var (sut, _, _) = CreateSut(_ => throw new HttpRequestException("offline"));

        await sut.SaveProfileAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Profil konnte nicht gespeichert werden.");
        sut.IsBusy.Should().BeFalse();
    }

    /// <summary>
    /// Change password async should reject mismatched confirmation without request.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldRejectMismatchedConfirmationWithoutRequest()
    {
        var (sut, factory, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.OK));
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "other-secret";

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Die neuen Passwörter stimmen nicht überein.");
        factory.Requests.Should().BeEmpty();
    }

    /// <summary>
    /// Change password async should clear fields on success.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldClearFieldsOnSuccess()
    {
        var (sut, factory, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var passwordInstance = sut.Password;
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "new-secret";

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeFalse();
        sut.Message.Should().Be("Passwort geändert.");
        sut.Password.Should().BeSameAs(passwordInstance);
        sut.Password.CurrentPassword.Should().BeEmpty();
        sut.Password.NewPassword.Should().BeEmpty();
        sut.Password.ConfirmPassword.Should().BeEmpty();
        factory.Requests[0].RequestUri!.AbsolutePath.Should().Be("/api/users/me/change-password");
    }

    /// <summary>
    /// Change password async should keep fields on server error.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldKeepFieldsOnServerError()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(HttpStatusCode.BadRequest, "Falsches Passwort."));
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "new-secret";

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Passwort konnte nicht geändert werden.");
        sut.Password.CurrentPassword.Should().Be("old-secret");
    }

    /// <summary>
    /// Change password async should report the specific localized text for a known server message
    /// (current password incorrect) instead of the generic password-change-failed fallback.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldReportCurrentPasswordIncorrect_ForKnownServerMessage()
    {
        var (sut, _, _) = CreateSut(_ => ApiClientTestFactory.Error(HttpStatusCode.BadRequest, "The current password is incorrect."));
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "new-secret";

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das aktuelle Passwort ist nicht korrekt.");
    }

    /// <summary>
    /// Change password async should handle transport failures.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldHandleTransportFailures()
    {
        var (sut, _, _) = CreateSut(_ => throw new HttpRequestException("offline"));

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Das Passwort konnte nicht geändert werden.");
        sut.IsBusy.Should().BeFalse();
    }

    /// <summary>
    /// Change password async should report the same not-signed-in message as <c>LoadAsync</c> when
    /// the server already invalidated the session, instead of the generic change-failed fallback.
    /// This covers the window between "Passwort geändert." and the auth cookie's own expiry, in
    /// which a second change attempt would otherwise fail without explanation.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldReportUnauthorized()
    {
        var (sut, _, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "new-secret";

        await sut.ChangePasswordAsync();

        sut.IsError.Should().BeTrue();
        sut.Message.Should().Be("Nicht angemeldet.");
    }

    /// <summary>
    /// Change password async should attribute its message to the password card, so the Razor
    /// component renders it there rather than in the profile card.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldSetMessageTargetToPassword()
    {
        var (sut, _, _) = CreateSut(_ => new HttpResponseMessage(HttpStatusCode.OK));
        sut.Password.CurrentPassword = "old-secret";
        sut.Password.NewPassword = "new-secret";
        sut.Password.ConfirmPassword = "new-secret";

        await sut.ChangePasswordAsync();

        sut.ActiveMessageTarget.Should().Be(UserProfileViewModel.MessageTarget.Password);
    }
}
