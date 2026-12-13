using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Rezepte.Tests.TestSupport;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Integration tests verifying that API mutations cannot be triggered cross-site with the website auth cookie
/// (Security F-04): cookie-authenticated mutations are rejected, and the remaining cookie-reachable
/// mutations (login, logout, form registration) require a valid antiforgery token.
/// </summary>
public sealed partial class CookieApiCsrfProtectionTests
{
    private const string Username = "csrfuser";
    private const string Password = "csrf-password-123";
    private const string AuthCookieName = "rezepte.auth";

    /// <summary>
    /// Mutation endpoints reject requests that are authenticated by the auth cookie only.
    /// </summary>
    [Fact]
    public async Task Mutations_ShouldRejectCookieOnlyAuthentication()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);
        await LoginWithCookieAsync(client);

        using (var tokenResponse = await client.GetAsync("/api/session/token"))
        {
            tokenResponse.StatusCode.Should().Be(HttpStatusCode.OK, "the cookie session itself must be valid");
        }

        var requests = new (HttpMethod Method, string Path, object? Body)[]
        {
            (HttpMethod.Post, "/api/cookbooks", new { name = "Forged", description = (string?)null }),
            (HttpMethod.Put, "/api/cookbooks/any-id", new { name = "Forged", description = (string?)null }),
            (HttpMethod.Delete, "/api/cookbooks/any-id", null),
            (HttpMethod.Post, "/api/cookbooks/reorder", new[] { "any-id" }),
            (HttpMethod.Post, "/api/cookbooks/any-id/recipes", new[] { "any-recipe" }),
            (HttpMethod.Delete, "/api/cookbooks/any-id/recipes/any-recipe", null),
            (HttpMethod.Post, "/api/cookbooks/import-url", new { url = "https://example.invalid/recipe" }),
            (HttpMethod.Delete, "/api/exports/any-id", null),
            (HttpMethod.Post, "/api/import/test-delete", new { url = "https://example.invalid/recipe" }),
            (HttpMethod.Post, "/api/recipes", new { title = "Forged" }),
            (HttpMethod.Put, "/api/users/me", new { email = "forged@example.invalid" }),
        };

        foreach (var (method, path, body) in requests)
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, $"{method} {path} must not accept cookie authentication");
        }
    }

    /// <summary>
    /// The read-only export download still accepts cookie authentication for direct browser links.
    /// </summary>
    [Fact]
    public async Task ExportDownload_ShouldAcceptCookieAuthentication()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);
        await LoginWithCookieAsync(client);

        using var response = await client.GetAsync("/api/exports/unknown-id/download");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Mutations keep working with the bearer token issued for the cookie session.
    /// </summary>
    [Fact]
    public async Task Mutations_ShouldAcceptBearerToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);
        await LoginWithCookieAsync(client);
        var token = await GetBearerTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/cookbooks")
        {
            Content = JsonContent.Create(new { name = "Bearer book", description = (string?)null })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);

        response.IsSuccessStatusCode.Should().BeTrue($"bearer-authenticated mutations must succeed, got {(int)response.StatusCode}");
    }

    /// <summary>
    /// Logout without an antiforgery token is rejected and keeps the session alive.
    /// </summary>
    [Fact]
    public async Task Logout_ShouldRejectRequestWithoutAntiforgeryToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);
        await LoginWithCookieAsync(client);

        using var response = await client.PostAsync("/api/session/logout?returnUrl=/login", new FormUrlEncodedContent([]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.TryGetValues("Set-Cookie", out var setCookies);
        (setCookies ?? []).Should().NotContain(c => c.StartsWith(AuthCookieName + "=", StringComparison.Ordinal));
        using var tokenResponse = await client.GetAsync("/api/session/token");
        tokenResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// Logout with the antiforgery token rendered by the layout signs the user out.
    /// </summary>
    [Fact]
    public async Task Logout_ShouldSucceedWithAntiforgeryTokenFromLayout()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);
        await LoginWithCookieAsync(client);
        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "/");

        using var response = await client.PostAsync("/api/session/logout?returnUrl=/login", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken)
        ]));

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        using var tokenResponse = await client.GetAsync("/api/session/token");
        tokenResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Login without an antiforgery token is rejected and does not issue an auth cookie (login CSRF).
    /// </summary>
    [Fact]
    public async Task Login_ShouldRejectRequestWithoutAntiforgeryToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);

        using var response = await client.PostAsync("/api/session/login?returnUrl=/", CreateLoginForm(antiforgeryToken: null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.TryGetValues("Set-Cookie", out var setCookies);
        (setCookies ?? []).Should().NotContain(c => c.StartsWith(AuthCookieName + "=", StringComparison.Ordinal));
    }

    /// <summary>
    /// A registration form post without an antiforgery token is rejected and creates no user.
    /// </summary>
    [Fact]
    public async Task RegisterForm_ShouldRejectRequestWithoutAntiforgeryToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();

        using var response = await client.PostAsync("/api/auth/register", CreateRegisterForm(antiforgeryToken: null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var homePage = await client.GetAsync("/");
        homePage.StatusCode.Should().Be(HttpStatusCode.Redirect);
        homePage.Headers.Location!.OriginalString.Should().EndWith("/register", "no user must have been created");
    }

    /// <summary>
    /// A registration form post with the antiforgery token rendered by the registration page succeeds.
    /// </summary>
    [Fact]
    public async Task RegisterForm_ShouldSucceedWithAntiforgeryTokenFromRegistrationPage()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "/register");

        using var response = await client.PostAsync("/api/auth/register", CreateRegisterForm(antiforgeryToken));

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().EndWith("/login");
    }

    /// <summary>
    /// Registration rejects simple cross-origin content types that are neither form nor JSON.
    /// </summary>
    [Fact]
    public async Task Register_ShouldRejectPlainTextContent()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();

        using var content = new StringContent(
            JsonSerializer.Serialize(new { username = Username, password = Password }), Encoding.UTF8, "text/plain");
        using var response = await client.PostAsync("/api/auth/register", content);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
    }

    /// <summary>
    /// Over plain HTTP (local network deployment), neither the antiforgery cookie nor the auth cookie sets Secure.
    /// </summary>
    [Fact]
    public async Task Cookies_ShouldOmitSecureFlagOverHttp()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateAnonymousClient();
        await RegisterWithJsonAsync(client);

        using var loginPage = await client.GetAsync("/login");
        loginPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var antiforgeryCookie = FindSetCookie(loginPage, ".AspNetCore.Antiforgery.");
        antiforgeryCookie.Should().ContainEquivalentOf("path=/");
        antiforgeryCookie.Should().NotContainEquivalentOf("; secure");

        var antiforgeryToken = ExtractAntiforgeryToken(await loginPage.Content.ReadAsStringAsync(), "/login");
        using var loginResponse = await client.PostAsync("/api/session/login?returnUrl=/", CreateLoginForm(antiforgeryToken));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var authCookie = FindSetCookie(loginResponse, AuthCookieName + "=");
        authCookie.Should().ContainEquivalentOf("path=/");
        authCookie.Should().NotContainEquivalentOf("; secure");
    }

    /// <summary>
    /// Over HTTPS at the domain root (subdomain reverse-proxy deployment), both the antiforgery cookie and the
    /// auth cookie carry the Secure flag and Path=/.
    /// </summary>
    [Fact]
    public async Task Cookies_ShouldSetSecureFlagOverHttpsAtRoot()
    {
        await using var factory = CreateFactory();
        using var client = CreateHttpsClient(factory, "https://app.example.test");
        await RegisterWithJsonAsync(client);

        using var loginPage = await client.GetAsync("/login");
        loginPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var antiforgeryCookie = FindSetCookie(loginPage, ".AspNetCore.Antiforgery.");
        antiforgeryCookie.Should().ContainEquivalentOf("path=/");
        antiforgeryCookie.Should().ContainEquivalentOf("; secure");

        var antiforgeryToken = ExtractAntiforgeryToken(await loginPage.Content.ReadAsStringAsync(), "/login");
        using var loginResponse = await client.PostAsync("/api/session/login?returnUrl=/", CreateLoginForm(antiforgeryToken));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var authCookie = FindSetCookie(loginResponse, AuthCookieName + "=");
        authCookie.Should().ContainEquivalentOf("path=/");
        authCookie.Should().ContainEquivalentOf("; secure");
    }

    /// <summary>
    /// Behind an HTTPS reverse proxy under a URL sub-path (PathBase), registration, login and logout enforce
    /// antiforgery validation and scope both cookies to the PathBase with the Secure flag.
    /// </summary>
    [Fact]
    public async Task PathBaseAndHttps_ShouldProtectRegisterLoginAndLogoutWithScopedSecureCookies()
    {
        const string pathBase = PathBaseSqliteFileWebApplicationFactory.PathBase;
        await using var factory = CreatePathBaseFactory();
        using var client = CreateHttpsClient(factory, "https://example.test");

        // X-Forwarded-Proto: https over an HTTP loopback connection must also mark the antiforgery cookie Secure.
        using (var forwardedClient = factory.CreateAnonymousClient())
        using (var forwardedRequest = new HttpRequestMessage(HttpMethod.Get, $"{pathBase}/register"))
        {
            forwardedRequest.Headers.Add("X-Forwarded-Proto", "https");
            using var forwardedResponse = await forwardedClient.SendAsync(forwardedRequest);
            forwardedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var forwardedAntiforgeryCookie = FindSetCookie(forwardedResponse, ".AspNetCore.Antiforgery.");
            forwardedAntiforgeryCookie.Should().ContainEquivalentOf($"path={pathBase}");
            forwardedAntiforgeryCookie.Should().ContainEquivalentOf("; secure");
        }

        // Registration form under PathBase: rejected without token, succeeds with token from rendered page.
        using (var registerWithoutToken = await client.PostAsync($"{pathBase}/api/auth/register", CreateRegisterForm(antiforgeryToken: null)))
        {
            registerWithoutToken.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var registerPage = await client.GetAsync($"{pathBase}/register");
        registerPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var registerAntiforgeryCookie = FindSetCookie(registerPage, ".AspNetCore.Antiforgery.");
        registerAntiforgeryCookie.Should().ContainEquivalentOf($"path={pathBase}");
        registerAntiforgeryCookie.Should().ContainEquivalentOf("; secure");
        var registerHtml = await registerPage.Content.ReadAsStringAsync();
        registerHtml.Should().Contain($"<base href=\"{pathBase}/\"");
        var registerToken = ExtractAntiforgeryToken(registerHtml, $"{pathBase}/register");

        using (var registerResponse = await client.PostAsync($"{pathBase}/api/auth/register", CreateRegisterForm(registerToken)))
        {
            registerResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
            registerResponse.Headers.Location!.OriginalString.Should().Be($"{pathBase}/login");
        }

        // Login form under PathBase: rejected without token, succeeds with token and scopes auth cookie to PathBase.
        using (var loginWithoutToken = await client.PostAsync($"{pathBase}/api/session/login?returnUrl=/", CreateLoginForm(antiforgeryToken: null)))
        {
            loginWithoutToken.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        var loginToken = await GetAntiforgeryTokenAsync(client, $"{pathBase}/login");
        using (var loginResponse = await client.PostAsync($"{pathBase}/api/session/login?returnUrl=/", CreateLoginForm(loginToken)))
        {
            loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
            loginResponse.Headers.Location!.OriginalString.Should().Be($"{pathBase}/");
            var authCookie = FindSetCookie(loginResponse, AuthCookieName + "=");
            authCookie.Should().ContainEquivalentOf($"path={pathBase}");
            authCookie.Should().ContainEquivalentOf("; secure");
        }

        // Logout form under PathBase: rejected without token, succeeds with token from layout.
        using (var logoutWithoutToken = await client.PostAsync($"{pathBase}/api/session/logout?returnUrl=/login", new FormUrlEncodedContent([])))
        {
            logoutWithoutToken.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        var logoutToken = await GetAntiforgeryTokenAsync(client, $"{pathBase}/");
        using (var logoutResponse = await client.PostAsync($"{pathBase}/api/session/logout?returnUrl=/login", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", logoutToken)
        ])))
        {
            logoutResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
            logoutResponse.Headers.Location!.OriginalString.Should().Be($"{pathBase}/login");
        }

        using var tokenAfterLogout = await client.GetAsync($"{pathBase}/api/session/token");
        tokenAfterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static SqliteFileWebApplicationFactory CreateFactory()
        => new(Path.Combine(Path.GetTempPath(), $"rezepte-csrf-{Guid.NewGuid():N}.db"));

    private static PathBaseSqliteFileWebApplicationFactory CreatePathBaseFactory()
        => new(Path.Combine(Path.GetTempPath(), $"rezepte-csrf-pathbase-{Guid.NewGuid():N}.db"));

    private static HttpClient CreateHttpsClient(WebApplicationFactory<Program> factory, string baseUrl)
        => factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(baseUrl)
        });

    private static string FindSetCookie(HttpResponseMessage response, string cookiePrefix)
    {
        response.Headers.TryGetValues("Set-Cookie", out var setCookies).Should().BeTrue("the response must include Set-Cookie headers");
        var cookie = setCookies!.FirstOrDefault(c => c.StartsWith(cookiePrefix, StringComparison.Ordinal));
        cookie.Should().NotBeNull($"expected a Set-Cookie header starting with '{cookiePrefix}'");
        return cookie!;
    }

    private static async Task RegisterWithJsonAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { username = Username, password = Password });
        response.EnsureSuccessStatusCode();
    }

    private static async Task LoginWithCookieAsync(HttpClient client)
    {
        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "/login");
        using var response = await client.PostAsync("/api/session/login?returnUrl=/", CreateLoginForm(antiforgeryToken));
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().NotContain("error");
    }

    private static async Task<string> GetBearerTokenAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/session/token");
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("The token response did not contain a token.");
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"{path} must render a form");
        var html = await response.Content.ReadAsStringAsync();
        return ExtractAntiforgeryToken(html, path);
    }

    private static string ExtractAntiforgeryToken(string html, string path)
    {
        var match = AntiforgeryTokenRegex().Match(html);
        match.Success.Should().BeTrue($"{path} must render an antiforgery token");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    private static FormUrlEncodedContent CreateLoginForm(string? antiforgeryToken)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("username", Username),
            new("password", Password),
            new("rememberMe", "false")
        };
        if (antiforgeryToken is not null)
        {
            fields.Add(new("__RequestVerificationToken", antiforgeryToken));
        }

        return new FormUrlEncodedContent(fields);
    }

    private static FormUrlEncodedContent CreateRegisterForm(string? antiforgeryToken)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Username", Username),
            new("Password", Password)
        };
        if (antiforgeryToken is not null)
        {
            fields.Add(new("__RequestVerificationToken", antiforgeryToken));
        }

        return new FormUrlEncodedContent(fields);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*?value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenRegex();
}
