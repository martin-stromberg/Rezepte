using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Components.Pages;

/// <summary>
/// Integration test verifying that the <c>/Error</c> page renders its German texts through the localizer.
/// </summary>
public sealed partial class ErrorPageTests
{
    /// <summary>
    /// GET /Error renders the German title, heading and both hint paragraphs, and not the former
    /// English texts.
    /// </summary>
    [Fact]
    public async Task ErrorPage_ShouldRenderGermanTexts()
    {
        await using var factory = new SqliteFileWebApplicationFactory(Path.Combine(Path.GetTempPath(), $"rezepte-error-page-{Guid.NewGuid():N}.db"));
        using var client = factory.CreateAnonymousClient();
        const string username = "errorpageuser";
        const string password = "error-password-123";
        using var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { username, password });
        registerResponse.EnsureSuccessStatusCode();

        var antiforgeryToken = await AntiforgeryTokenHelper.GetAntiforgeryTokenAsync(client, "/login");
        using var loginResponse = await client.PostAsync("/api/session/login?returnUrl=/", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("username", username),
            new KeyValuePair<string, string>("password", password),
            new KeyValuePair<string, string>("rememberMe", "false"),
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgeryToken)
        ]));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);

        using var response = await client.GetAsync("/Error");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        // The whole page also renders MainLayout's "#blazor-error-ui" banner, whose own text contains
        // the unrelated word "Fehler" too. Checking the page body as a whole for "Fehler" would not
        // catch a regression where the Error page's own title or heading were changed to English, so
        // the title and heading are extracted and asserted individually instead.
        var titleMatch = PageTitleRegex().Match(html);
        titleMatch.Success.Should().BeTrue("the page must render a <title> element");
        titleMatch.Groups["text"].Value.Should().Contain("Fehler");

        var headingMatch = PageHeadingRegex().Match(html);
        headingMatch.Success.Should().BeTrue("the page must render an <h1> heading");
        headingMatch.Groups["text"].Value.Should().Contain("Fehler");

        html.Should().Contain("Die Entwicklungsumgebung sollte für bereitgestellte Anwendungen nicht aktiviert sein.");
        html.Should().Contain("Durch den Wechsel in die Entwicklungsumgebung werden detailliertere Informationen zum aufgetretenen Fehler angezeigt.");
        html.Should().Contain("Aktivieren Sie für die lokale Fehlersuche die Entwicklungsumgebung");
        html.Should().NotContain("Swapping to");
        html.Should().NotContain("For local debugging");
    }

    [GeneratedRegex("<title>(?<text>[^<]*)</title>")]
    private static partial Regex PageTitleRegex();

    [GeneratedRegex("<h1[^>]*>(?<text>[^<]*)</h1>")]
    private static partial Regex PageHeadingRegex();
}
