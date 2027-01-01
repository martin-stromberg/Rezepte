using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web;
using Rezepte.Web.Components.Pages;
using Rezepte.Web.Components.Shared;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// End-to-end bUnit tests for <see cref="Calendar"/> against the real
/// <see cref="Rezepte.Web.Controllers.CalendarController"/>/<see cref="Rezepte.Web.Services.CalendarService"/> pipeline (via a
/// <see cref="SqliteFileWebApplicationFactory"/>), proving that an event stored as a naive
/// local wall-clock value (see <c>CalendarService.CreateEventAsync</c>) is displayed on the
/// correct local day and time, and is not excluded by the month-boundary query. These tests
/// reproduce the usability-review finding that a redundant <c>.ToLocalTime()</c> call on an
/// already-local <c>Occurrence</c> shifts the displayed time by the machine's UTC offset and
/// can misattribute an event near midnight to the wrong calendar day.
/// </summary>
public sealed class CalendarPageDateTimeTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rezepte-calendar-{Guid.NewGuid():N}.db"));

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
    /// An event scheduled late at night (23:30) on the last day of the currently displayed
    /// month must still be shown with its saved time: the month boundaries sent to the server
    /// must not be converted to a real UTC instant, because the server compares them against
    /// the naive local wall-clock value it stored, without any Kind-aware conversion.
    /// </summary>
    [Fact]
    public async Task Calendar_ShouldDisplayEvent_OnTheLastDayOfTheDisplayedMonth()
    {
        var today = DateTime.Today;
        var lastDayOfMonth = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, lastDayOfMonth, new TimeSpan(23, 30, 0));

        var cut = RenderCalendar(client);

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("23:30"), TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// An event scheduled late at night (23:30), away from any month boundary, must be grouped
    /// under the day it was actually saved for, not shifted to the next calendar day by a
    /// redundant local-time conversion of an already-local value.
    /// </summary>
    [Fact]
    public async Task Calendar_ShouldGroupEvent_UnderItsSavedLocalDay()
    {
        var targetMonth = DateTime.Today.AddMonths(1);
        var day = new DateTime(targetMonth.Year, targetMonth.Month, 15);
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, day, new TimeSpan(23, 30, 0));

        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));
        await ClickNextMonthAsync(cut);

        cut.WaitForAssertion(() =>
        {
            var dayCard = FindDayCard(cut, day);
            dayCard.Should().NotBeNull("the event must appear under {0:yyyy-MM-dd}, its saved local day", day);
            dayCard!.Should().Contain("23:30");
        }, TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// Opening the edit dialog for an existing event must prefill the saved local date and
    /// time unchanged; a redundant local-time conversion of the already-local occurrence can
    /// shift the date shown in the dialog to the next day, and silently move the event by a
    /// day on the next save without any content change.
    /// </summary>
    [Fact]
    public async Task Calendar_Edit_ShouldPrefillTheSavedLocalDateAndTime()
    {
        // Today itself: always within the currently displayed month, and never filtered out as
        // a past day (Calendar.razor hides past days by default), on any day of the year. A
        // fixed offset from the month end (e.g. "last day - 2") fails on the month's last one or
        // two days, where that offset lands in the past relative to "today".
        var day = DateTime.Today;
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, day, new TimeSpan(23, 30, 0));

        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("23:30"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-secondary").Click());

        cut.WaitForAssertion(() =>
        {
            var dateInput = cut.Find("input[type=date]");
            dateInput.GetAttribute("value").Should().Be(day.ToString("yyyy-MM-dd"),
                "the edit dialog must prefill the day the event was actually saved for");
        }, TimeSpan.FromSeconds(10));
    }

    private IRenderedComponent<Calendar> RenderCalendar(HttpClient client)
    {
        var navigationManager = new TestNavigationManager();
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<Calendar>>(NullLogger<Calendar>.Instance);
        _context.Services.AddSingleton<ILogger<CalendarEventDialog>>(NullLogger<CalendarEventDialog>.Instance);
        _context.Services.AddSingleton<NavigationManager>(navigationManager);
        _context.Services.AddSingleton(new ApiClient(client, navigationManager));
        _context.Services.AddSingleton(new Mock<IRecipeService>(MockBehavior.Loose).Object);
        return _context.Render<Calendar>();
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(userId, "calendar-test-user", isAdmin: false);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task CreateEventAsync(HttpClient client, DateTime startDate, TimeSpan timeOfDay)
    {
        var response = await client.PostAsJsonAsync("api/calendar", new
        {
            recipeId = (string?)null,
            startDate,
            timeOfDay,
            portions = 1,
            recurrence = RecurrenceType.None,
            recurrenceDays = WeekDays.None
        });
        response.EnsureSuccessStatusCode();
    }

    private static async Task ClickNextMonthAsync(IRenderedComponent<Calendar> cut)
    {
        await cut.InvokeAsync(() => cut.FindAll("button.btn-outline-secondary.btn-sm")[1].Click());
    }

    private static string? FindDayCard(IRenderedComponent<Calendar> cut, DateTime day)
    {
        var dayHeading = day.ToString("dd. MMMM", System.Globalization.CultureInfo.CurrentCulture);
        foreach (var card in cut.FindAll(".day-card"))
        {
            if (card.TextContent.Contains(dayHeading))
            {
                return card.TextContent;
            }
        }

        return null;
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }
}
