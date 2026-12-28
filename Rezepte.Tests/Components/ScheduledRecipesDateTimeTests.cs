using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Rezepte.Tests.TestSupport;
using Rezepte.Tests.ViewModels;
using Rezepte.Web;
using Rezepte.Web.Components.Shared;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// End-to-end bUnit test for <see cref="ScheduledRecipes"/> against the real
/// <see cref="Rezepte.Web.Controllers.CalendarController"/>/<see cref="CalendarService"/>
/// pipeline, reproducing the usability-review finding that <c>GetDayLabel</c> applied a
/// redundant <c>.ToLocalTime()</c> to the already-local occurrence, which can shift an event
/// scheduled for today, late at night, into tomorrow's label.
/// </summary>
public sealed class ScheduledRecipesDateTimeTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rezepte-scheduled-{Guid.NewGuid():N}.db"));

    private readonly BunitContext _context = new();

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _context.Dispose();
        await _factory.DisposeAsync();
    }

    /// <summary>
    /// An event scheduled for today, late at night (23:30), must still be labeled "Heute":
    /// a redundant local-time conversion of the already-local occurrence shifts it by the
    /// machine's UTC offset and can push it into tomorrow's date.
    /// </summary>
    [Fact]
    public async Task ScheduledRecipes_ShouldLabelLateNightEvent_AsToday()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(userId, "scheduled-test-user", isAdmin: false);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var recipeId = await CreateRecipeAsync(client);
        await CreateEventAsync(client, recipeId, DateTime.Today, new TimeSpan(23, 30, 0));

        var cut = RenderScheduledRecipes(client);

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Heute"), TimeSpan.FromSeconds(10));
        cut.Markup.Should().NotContain("Morgen");
    }

    /// <summary>
    /// Reproduces the regression introduced by 12f515e: <c>DateTime.Now.Date</c> carries
    /// <see cref="DateTimeKind.Local"/>, so formatting it with "o" appends the machine's UTC
    /// offset (or "Z"). The server treats "from"/"to" as naive local wall-clock values without
    /// any Kind-aware conversion (see <see cref="Rezepte.Tests.Services.CalendarDateTimeWireFormatTests"/>), so an
    /// offset on the wire shifts the query window by the machine's UTC offset. This must hold
    /// regardless of the test machine's actual time zone, so it inspects the request URL
    /// directly instead of depending on a particular offset.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldSendFromAndToWithoutAnyTimeZoneMarker()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, """{"items":[]}"""));
        var cut = RenderScheduledRecipes(factory);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("skeleton"), TimeSpan.FromSeconds(10));

        var request = factory.Requests.Single(r => r.RequestUri!.AbsolutePath == "/api/calendar");
        var query = Uri.UnescapeDataString(request.RequestUri!.Query);
        var fromValue = Regex.Match(query, @"from=([^&]+)").Groups[1].Value;
        var toValue = Regex.Match(query, @"to=([^&]+)").Groups[1].Value;

        fromValue.Should().MatchRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d+$",
            "a local-kind DateTime formatted with \"o\" would append a UTC offset or \"Z\"");
        toValue.Should().MatchRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d+$",
            "a local-kind DateTime formatted with \"o\" would append a UTC offset or \"Z\"");
    }

    private IRenderedComponent<ScheduledRecipes> RenderScheduledRecipes(ApiClientTestFactory factory)
    {
        var navigationManager = new TestNavigationManager();
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<ScheduledRecipes>>(NullLogger<ScheduledRecipes>.Instance);
        _context.Services.AddSingleton<NavigationManager>(navigationManager);
        _context.Services.AddSingleton(factory.Create());
        return _context.Render<ScheduledRecipes>();
    }

    private IRenderedComponent<ScheduledRecipes> RenderScheduledRecipes(HttpClient client)
    {
        var navigationManager = new TestNavigationManager();
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<ScheduledRecipes>>(NullLogger<ScheduledRecipes>.Instance);
        _context.Services.AddSingleton<NavigationManager>(navigationManager);
        _context.Services.AddSingleton(new ApiClient(client, navigationManager));
        return _context.Render<ScheduledRecipes>();
    }

    private static async Task<string> CreateRecipeAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("api/recipes", new
        {
            title = $"Testgericht {Guid.NewGuid():N}"[..20],
            steps = Array.Empty<object>()
        });
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.Should().BeTrue(body);
        using var document = System.Text.Json.JsonDocument.Parse(body);
        return document.RootElement.GetProperty("id").GetString()!;
    }

    private static async Task CreateEventAsync(HttpClient client, string recipeId, DateTime startDate, TimeSpan timeOfDay)
    {
        var response = await client.PostAsJsonAsync("api/calendar", new
        {
            recipeId,
            startDate,
            timeOfDay,
            portions = 1,
            recurrence = RecurrenceType.None,
            recurrenceDays = WeekDays.None
        });
        response.EnsureSuccessStatusCode();
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }
}
