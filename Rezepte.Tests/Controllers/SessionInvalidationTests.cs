using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestSupport;
using Rezepte.Web.Data;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Integration tests verifying that cookie sessions and API tokens follow the current user state
/// (Issue #270): role removal, deletion, password change and logout invalidate existing sessions.
/// </summary>
public sealed partial class SessionInvalidationTests
{
    private const string Username = "sessionuser";
    private const string Password = "session-password-123";
    private const string AuthCookieName = "rezepte.auth";

    /// <summary>
    /// The login cookie uses the configured sliding lifetime instead of a fixed eight-day expiry.
    /// </summary>
    [Fact]
    public async Task Login_ShouldNotSetFixedEightDayExpiry()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);

        var authCookie = await LoginAsync(client);

        authCookie.Should().NotContainEquivalentOf("expires=", "non-persistent sessions must not get a fixed expiry");
    }

    /// <summary>
    /// Removing the admin role invalidates existing cookie sessions immediately.
    /// </summary>
    [Fact]
    public async Task RoleRemoval_ShouldRejectExistingCookieSession()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);
        await LoginAsync(client);
        ReadRoles(await GetTokenAsync(client)).Should().Contain("Admin");

        await WithUsersAsync(factory, async users =>
        {
            var user = await users.FindByUsernameAsync(Username, CancellationToken.None);
            var (ok, _) = await users.UpdateUserAsync(user!.Id, user.Username, user.Email, false, CancellationToken.None);
            ok.Should().BeTrue();
        });

        using var response = await client.GetAsync("/api/session/token");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Deleting the user invalidates existing cookie sessions and the cached API token.
    /// </summary>
    [Fact]
    public async Task Deletion_ShouldRejectExistingCookieSessionAndDropToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);
        await LoginAsync(client);
        await GetTokenAsync(client);
        var userId = await GetUserIdAsync(factory);

        await WithUsersAsync(factory, async users =>
        {
            var (ok, _) = await users.DeleteAsync(userId, CancellationToken.None);
            ok.Should().BeTrue();
        });

        using var response = await client.GetAsync("/api/session/token");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        factory.Services.GetRequiredService<ITokenService>().GetToken(userId).Should().BeNull();
    }

    /// <summary>
    /// Changing the password invalidates existing cookie sessions.
    /// </summary>
    [Fact]
    public async Task PasswordChange_ShouldRejectExistingCookieSession()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);
        await LoginAsync(client);
        var userId = await GetUserIdAsync(factory);

        await WithUsersAsync(factory, async users =>
        {
            var (ok, _) = await users.ChangePasswordAsync(userId, Password, Password + "-new", CancellationToken.None);
            ok.Should().BeTrue();
        });

        using var response = await client.GetAsync("/api/session/token");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Logout removes the cached API token immediately.
    /// </summary>
    [Fact]
    public async Task Logout_ShouldRemoveCachedToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);
        await LoginAsync(client);
        await GetTokenAsync(client);
        var userId = await GetUserIdAsync(factory);
        var tokens = factory.Services.GetRequiredService<ITokenService>();
        tokens.GetToken(userId).Should().NotBeNull();

        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "/");
        using var logout = await client.PostAsync("/api/session/logout?returnUrl=/login", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken)
        ]));

        logout.StatusCode.Should().Be(HttpStatusCode.Redirect);
        tokens.GetToken(userId).Should().BeNull();
    }

    /// <summary>
    /// The token endpoint takes the admin role from the database, not from the cookie claims.
    /// </summary>
    [Fact]
    public async Task TokenEndpoint_ShouldUseCurrentAdminFlagFromDatabase()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterAsync(client);
        await LoginAsync(client);
        ReadRoles(await GetTokenAsync(client)).Should().Contain("Admin");

        // Change the flag directly in the database: the cached session state still accepts the cookie,
        // but the issued token must reflect the stored user.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            var user = await db.Users.SingleAsync(u => u.Username == Username);
            user.IsAdmin = false;
            await db.SaveChangesAsync();
        }

        ReadRoles(await GetTokenAsync(client)).Should().NotContain("Admin");
    }

    private static SqliteFileWebApplicationFactory CreateFactory()
        => new(Path.Combine(Path.GetTempPath(), $"rezepte-session-{Guid.NewGuid():N}.db"));

    private static async Task WithUsersAsync(SqliteFileWebApplicationFactory factory, Func<IUserService, Task> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<IUserService>());
    }

    private static async Task<string> GetUserIdAsync(SqliteFileWebApplicationFactory factory)
    {
        string? userId = null;
        await WithUsersAsync(factory, async users => userId = (await users.FindByUsernameAsync(Username, CancellationToken.None))!.Id);
        return userId!;
    }

    private static async Task RegisterAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { username = Username, password = Password });
        response.EnsureSuccessStatusCode();
    }

    private static async Task<string> LoginAsync(HttpClient client)
    {
        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "/login");
        using var response = await client.PostAsync("/api/session/login?returnUrl=/", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("username", Username),
            new KeyValuePair<string, string>("password", Password),
            new KeyValuePair<string, string>("rememberMe", "false"),
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken)
        ]));
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().NotContain("error");
        return response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(AuthCookieName + "=", StringComparison.Ordinal));
    }

    private static async Task<string> GetTokenAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/session/token");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("token").GetString()!;
    }

    private static IEnumerable<string> ReadRoles(string jwt)
        => new JwtSecurityTokenHandler().ReadJwtToken(jwt).Claims
            .Where(c => c.Type is "role" or ClaimTypes.Role)
            .Select(c => c.Value);

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var match = AntiforgeryTokenRegex().Match(await response.Content.ReadAsStringAsync());
        match.Success.Should().BeTrue($"{path} must render an antiforgery token");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*?value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenRegex();
}
