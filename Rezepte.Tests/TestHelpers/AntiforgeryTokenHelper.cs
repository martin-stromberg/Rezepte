using System.Net;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Extracts the antiforgery token rendered as a hidden <c>__RequestVerificationToken</c> field by
/// a Razor form, for integration tests that submit that form through a plain
/// <see cref="HttpClient"/> POST instead of through a browser.
/// </summary>
internal static partial class AntiforgeryTokenHelper
{
    /// <summary>
    /// GETs <paramref name="path"/> and extracts the value of the hidden
    /// <c>__RequestVerificationToken</c> field rendered on that page.
    /// </summary>
    /// <param name="client">The HTTP client to GET with.</param>
    /// <param name="path">The path of the page that renders the antiforgery form field.</param>
    /// <param name="statusCodeAssertionReason">
    /// An optional reason passed to the response status code assertion, for callers that want a
    /// more specific failure message than the default.
    /// </param>
    /// <returns>A task that resolves to the decoded token value.</returns>
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path, string? statusCodeAssertionReason = null)
    {
        using var response = await client.GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK, statusCodeAssertionReason ?? string.Empty);
        var html = await response.Content.ReadAsStringAsync();
        return ExtractToken(html, path);
    }

    /// <summary>
    /// Extracts the value of the hidden <c>__RequestVerificationToken</c> field from already-read
    /// page HTML, for callers that need the rest of that same response body too and so cannot use
    /// <see cref="GetAntiforgeryTokenAsync"/>.
    /// </summary>
    /// <param name="html">The page HTML to search.</param>
    /// <param name="path">The path the HTML was read from, used only in the failure message.</param>
    /// <returns>The decoded token value.</returns>
    public static string ExtractToken(string html, string path)
    {
        var match = AntiforgeryTokenRegex().Match(html);
        match.Success.Should().BeTrue($"{path} must render an antiforgery token");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*?value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenRegex();
}
