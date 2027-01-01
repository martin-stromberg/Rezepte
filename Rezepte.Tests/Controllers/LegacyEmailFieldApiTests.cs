using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Integration tests verifying that an "email" field sent by an outdated client is silently
/// ignored by the user profile and admin user management endpoints, now that the <c>Email</c>
/// column has been removed from the <c>User</c> entity.
/// </summary>
public sealed class LegacyEmailFieldApiTests
{
    private const string Username = "legacyemailuser";
    private const string Password = "legacy-password-123";

    /// <summary>
    /// Updating the own profile with a legacy "email" field succeeds and ignores the field.
    /// </summary>
    [Fact]
    public async Task UpdateMe_ShouldIgnoreEmail_WhenProvided()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client, Username, Password);
        var token = await LoginAndGetBearerTokenAsync(client, Username, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PutAsJsonAsync("/api/users/me", new
        {
            username = Username,
            email = "legacy@example.invalid"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.TryGetProperty("email", out _).Should().BeFalse("the response must not contain an email field");
        document.RootElement.GetProperty("username").GetString().Should().Be(Username);
    }

    /// <summary>
    /// Updating the own profile with a legacy "email" field that is not even a syntactically valid
    /// e-mail address still succeeds. All prior cases used a well-formed address, which would not
    /// have caught a regression where a leftover server-side e-mail check (e.g. an
    /// <c>[EmailAddress]</c> attribute or a service-level format check) still silently rejected only
    /// malformed values while happening to let valid-looking ones through.
    /// </summary>
    [Fact]
    public async Task UpdateMe_ShouldIgnoreEmail_WhenValueIsNotASyntacticallyValidAddress()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client, Username, Password);
        var token = await LoginAndGetBearerTokenAsync(client, Username, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PutAsJsonAsync("/api/users/me", new
        {
            username = Username,
            email = "not-an-address"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.TryGetProperty("email", out _).Should().BeFalse("the response must not contain an email field");
        document.RootElement.GetProperty("username").GetString().Should().Be(Username);
    }

    /// <summary>
    /// Creating a user through the admin endpoint with a legacy "email" field that is not a
    /// syntactically valid e-mail address still succeeds, for the same reason as
    /// <see cref="UpdateMe_ShouldIgnoreEmail_WhenValueIsNotASyntacticallyValidAddress"/>.
    /// </summary>
    [Fact]
    public async Task AdminCreate_ShouldIgnoreEmail_WhenValueIsNotASyntacticallyValidAddress()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client, Username, Password);
        var token = await LoginAndGetBearerTokenAsync(client, Username, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var createResponse = await client.PostAsJsonAsync("/api/admin/users", new
        {
            username = "legacyinvalidemail",
            password = "legacy-password-789",
            isAdmin = false,
            email = "not-an-address"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var createdDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        createdDocument.RootElement.TryGetProperty("email", out _).Should().BeFalse("the created-user response must not contain an email field");
    }

    /// <summary>
    /// Creating and updating a user through the admin endpoint with a legacy "email" field
    /// succeeds and ignores the field.
    /// </summary>
    [Fact]
    public async Task AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client, Username, Password);
        var token = await LoginAndGetBearerTokenAsync(client, Username, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var createResponse = await client.PostAsJsonAsync("/api/admin/users", new
        {
            username = "legacycreated",
            password = "legacy-password-456",
            isAdmin = false,
            email = "legacy-created@example.invalid"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var createdDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        createdDocument.RootElement.TryGetProperty("email", out _).Should().BeFalse("the created-user response must not contain an email field");
        var createdId = createdDocument.RootElement.GetProperty("id").GetString();

        using var updateResponse = await client.PutAsJsonAsync($"/api/admin/users/{createdId}", new
        {
            username = "legacycreated",
            isAdmin = true,
            email = "legacy-updated@example.invalid"
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var listResponse = await client.GetAsync("/api/admin/users");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var listDocument = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        var updatedUser = listDocument.RootElement.EnumerateArray()
            .Single(u => u.GetProperty("id").GetString() == createdId);
        updatedUser.TryGetProperty("email", out _).Should().BeFalse("the user list response must not contain an email field");
        updatedUser.GetProperty("isAdmin").GetBoolean().Should().BeTrue();
    }

    private static SqliteFileWebApplicationFactory CreateFactory()
        => new(Path.Combine(Path.GetTempPath(), $"rezepte-legacy-email-{Guid.NewGuid():N}.db"));

    private static async Task RegisterAsync(HttpClient client, string username, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { username, password });
        response.EnsureSuccessStatusCode();
    }

    private static async Task<string> LoginAndGetBearerTokenAsync(HttpClient client, string username, string password)
    {
        var antiforgeryToken = await AntiforgeryTokenHelper.GetAntiforgeryTokenAsync(client, "/login");
        using var loginResponse = await client.PostAsync("/api/session/login?returnUrl=/", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("username", username),
            new KeyValuePair<string, string>("password", password),
            new KeyValuePair<string, string>("rememberMe", "false"),
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken)
        ]));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        loginResponse.Headers.Location!.OriginalString.Should().NotContain("error");

        using var tokenResponse = await client.GetAsync("/api/session/token");
        tokenResponse.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("The token response did not contain a token.");
    }
}
