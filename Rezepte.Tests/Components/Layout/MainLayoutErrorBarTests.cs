using System.Net;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Components.Layout;

/// <summary>
/// Integration test verifying that <c>MainLayout</c>'s unhandled-error bar renders its German
/// texts through the localizer.
/// </summary>
public sealed class MainLayoutErrorBarTests
{
    /// <summary>
    /// GET /login renders the unhandled-error bar with the German error and reload texts, and not
    /// the former English texts.
    /// </summary>
    [Fact]
    public async Task ErrorBar_ShouldRenderGermanTexts()
    {
        await using var factory = new SqliteFileWebApplicationFactory(Path.Combine(Path.GetTempPath(), $"rezepte-mainlayout-errorbar-{Guid.NewGuid():N}.db"));
        using var client = factory.CreateAnonymousClient();

        using var response = await client.GetAsync("/login");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();

        html.Should().Contain("id=\"blazor-error-ui\"");
        html.Should().Contain("Es ist ein unerwarteter Fehler aufgetreten.");
        html.Should().Contain("Neu laden");
        html.Should().NotContain("An unhandled error has occurred.");
        html.Should().NotContain(">Reload<");
    }
}
