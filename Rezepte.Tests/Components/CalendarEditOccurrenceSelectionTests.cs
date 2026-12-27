using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Tests.TestSupport;
using Rezepte.Tests.ViewModels;
using Rezepte.Web;
using Rezepte.Web.Components.Pages;
using Rezepte.Web.Components.Shared;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// bUnit tests for <see cref="Calendar"/>'s <c>Edit</c> method, covering the root cause behind
/// several usability/code-review findings: before the fix, <c>Edit</c> looked up the clicked
/// occurrence by <c>EventId</c> alone, which, for a weekly recurring series, returns whichever
/// occurrence happens to be chronologically first in the currently displayed month, not the one
/// the user actually clicked. These tests also cover the follow-on hardening: refusing to open
/// the dialog for a recurring series when its real series data could not be loaded, falling back
/// safely for non-recurring events, and discarding a stale response from an outdated request.
/// </summary>
public sealed class CalendarEditOccurrenceSelectionTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rezepte-calendar-edit-{Guid.NewGuid():N}.db"));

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
    /// Clicking "Bearbeiten" on a later occurrence of a weekly series (not the chronologically
    /// first one in the displayed month) must prefill the dialog with the date actually clicked,
    /// not the first occurrence's date; before the fix, <c>FirstOrDefault(o =&gt; o.EventId ==
    /// eventId)</c> always returned the latter.
    /// </summary>
    [Fact]
    public async Task Edit_OfRecurringSeries_ShouldShowTheClickedOccurrenceDate_NotTheFirstOccurrenceInTheMonth()
    {
        var today = DateTime.Today;
        // A Monday a few weeks before the current month started, so the series' own unexpanded
        // StartDate falls outside the displayed month and only expanded Monday occurrences of
        // the current month appear in Calendar's occurrence list.
        var seriesStart = PreviousMonday(new DateTime(today.Year, today.Month, 1).AddMonths(-1).AddDays(7));
        var firstMondayOfMonth = FirstWeekdayOfMonth(today.Year, today.Month, DayOfWeek.Monday);
        var laterMonday = firstMondayOfMonth.AddDays(14); // third Monday of the displayed month
        if (laterMonday.Month != today.Month)
        {
            // Rare months without a third Monday: fall back to the second one, still different
            // from the first and still well within the month.
            laterMonday = firstMondayOfMonth.AddDays(7);
        }

        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, seriesStart, WeekDays.Monday);

        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        // The chosen Mondays may fall before "today"; past days are hidden by default.
        await cut.InvokeAsync(() => cut.FindAll("button.btn-outline-secondary.btn-sm")[2].Click());

        var laterDayCard = WaitForDayCard(cut, laterMonday);
        var editButton = laterDayCard.QuerySelector(".action-buttons .btn-outline-secondary");
        editButton.Should().NotBeNull("the later occurrence must render its own edit button");
        await cut.InvokeAsync(() => editButton!.Click());

        cut.WaitForAssertion(() =>
        {
            var dateInput = cut.Find("input[type=date]");
            dateInput.GetAttribute("value").Should().Be(laterMonday.ToString("yyyy-MM-dd"),
                "the dialog must show the date of the occurrence that was actually clicked");
            dateInput.GetAttribute("value").Should().NotBe(firstMondayOfMonth.ToString("yyyy-MM-dd"),
                "it must not fall back to the chronologically first occurrence in the displayed month");
        }, TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// If <c>GET api/calendar/{id}</c> fails for a weekly recurring occurrence, <c>Edit</c> must
    /// not open the dialog with a possibly wrong date assumption (which could silently move the
    /// series start and drop earlier occurrences on save); it must show an error instead.
    /// </summary>
    [Fact]
    public async Task Edit_WhenLoadingTheOriginalEventFails_ForARecurringSeries_ShouldShowErrorAndNotOpenTheDialog()
    {
        var today = DateTime.Today;
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, ListJson("event-1", today, RecurrenceType.Weekly, WeekDays.Monday));
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar/event-1")
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });

        var cut = RenderCalendar(factory);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-secondary").Click());

        cut.WaitForAssertion(() => cut.Find(".alert-danger").TextContent.Should().NotBeNullOrWhiteSpace(), TimeSpan.FromSeconds(10));
        cut.FindAll("input[type=date]").Should().BeEmpty("the dialog must not open for a recurring event whose series data could not be loaded");
    }

    /// <summary>
    /// The error shown when <c>GET api/calendar/{id}</c> fails must not linger forever once the
    /// user has moved on to a different month; before the fix, nothing reset <c>editError</c> on
    /// month navigation, so it stayed visible even though it no longer described anything the
    /// user was currently looking at.
    /// </summary>
    [Fact]
    public async Task Edit_WhenLoadingTheOriginalEventFails_ThenChangingMonth_ShouldClearTheError()
    {
        var today = DateTime.Today;
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, ListJson("event-1", today, RecurrenceType.Weekly, WeekDays.Monday));
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar/event-1")
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });

        var cut = RenderCalendar(factory);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-secondary").Click());
        cut.WaitForAssertion(() => cut.Find(".alert-danger").TextContent.Should().NotBeNullOrWhiteSpace(), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.FindAll("button.btn-outline-secondary.btn-sm")[1].Click());
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        cut.FindAll(".alert-danger").Should().BeEmpty("changing the month must clear a now-outdated edit-load error");
    }

    /// <summary>
    /// Editing a later occurrence of a weekly series and saving it unchanged must keep the
    /// series' real start: Calendar passes that occurrence's real <c>SeriesStartDate</c> to the
    /// dialog so an untouched date is sent back as the series' original start, not the clicked
    /// occurrence's date. This exercises the real API end-to-end (not a mocked response), so it
    /// fails if that wiring is reverted even though no mocked test would notice.
    /// </summary>
    [Fact]
    public async Task Edit_OfLaterOccurrence_WhenSavedUnchanged_ShouldKeepTheEarlierOccurrenceAtTheRealSeriesStart()
    {
        var today = DateTime.Today;
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, today, WeekDayFlagOf(today.DayOfWeek));

        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.FindAll("button.btn-outline-secondary.btn-sm")[1].Click());
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => cut.FindAll(".action-buttons .btn-outline-secondary").Should().NotBeEmpty(
            "the weekly series must still have an occurrence in the next month"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.FindAll(".action-buttons .btn-outline-secondary")[0].Click());

        cut.WaitForAssertion(() => cut.Find(".calendar-dialog-container input[type=date]"), TimeSpan.FromSeconds(10));
        await cut.InvokeAsync(() => cut.Find(".calendar-dialog-container button.btn-primary").Click());
        cut.WaitForAssertion(() => cut.FindAll(".calendar-dialog-container").Should().BeEmpty(), TimeSpan.FromSeconds(10));

        var response = await client.GetAsync($"api/calendar?from={today:yyyy-MM-dd}&to={today.AddDays(1):yyyy-MM-dd}");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("\"recurrenceDays\"",
            "the original series-start occurrence must still exist after saving a later occurrence unchanged");
    }

    private static WeekDays WeekDayFlagOf(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => WeekDays.Monday,
        DayOfWeek.Tuesday => WeekDays.Tuesday,
        DayOfWeek.Wednesday => WeekDays.Wednesday,
        DayOfWeek.Thursday => WeekDays.Thursday,
        DayOfWeek.Friday => WeekDays.Friday,
        DayOfWeek.Saturday => WeekDays.Saturday,
        DayOfWeek.Sunday => WeekDays.Sunday,
        _ => throw new ArgumentOutOfRangeException(nameof(day))
    };

    /// <summary>
    /// If <c>GET api/calendar/{id}</c> fails for a non-recurring event, there is no series start
    /// that a wrong date assumption could move, so <c>Edit</c> must still fall back to the
    /// already-displayed occurrence data and open the dialog, as it did before the hardening.
    /// </summary>
    [Fact]
    public async Task Edit_WhenLoadingTheOriginalEventFails_ForANonRecurringEvent_ShouldFallBackAndOpenTheDialog()
    {
        var today = DateTime.Today;
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, ListJson("event-1", today, RecurrenceType.None, WeekDays.None));
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar/event-1")
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });

        var cut = RenderCalendar(factory);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-secondary").Click());

        cut.WaitForAssertion(() =>
        {
            cut.Find("input[type=date]").GetAttribute("value").Should().Be(today.ToString("yyyy-MM-dd"));
        }, TimeSpan.FromSeconds(10));
        cut.FindAll(".alert-danger").Should().BeEmpty();
    }

    /// <summary>
    /// Clicking "Bearbeiten" on event A, then quickly on event B before A's
    /// <c>GET api/calendar/{id}</c> response has arrived, must leave the dialog showing B's
    /// data; A's response arriving afterward must not overwrite it.
    /// </summary>
    [Fact]
    public async Task Edit_CalledAgainForADifferentEvent_WhileTheFirstRequestIsStillPending_ShouldKeepTheSecondEventsData()
    {
        var today = DateTime.Today;
        var releaseEventA = new TaskCompletionSource();
        var factory = new ApiClientTestFactory(async request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, TwoItemListJson(today));
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar/event-a")
            {
                await releaseEventA.Task;
                return ApiClientTestFactory.Json(HttpStatusCode.OK, EventJson("event-a", null, today, RecurrenceType.None, WeekDays.None, portions: 1));
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/calendar/event-b")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, EventJson("event-b", null, today, RecurrenceType.None, WeekDays.None, portions: 9));
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });

        var cut = RenderCalendar(factory);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("lade…"), TimeSpan.FromSeconds(10));
        cut.FindAll(".action-buttons .btn-outline-secondary").Count.Should().Be(2);

        // Fire-and-forget: Edit("event-a") awaits the still-pending GET and must not block here.
        // Clicking it still triggers a render once its handler hits that await, which can
        // invalidate element references captured beforehand; re-query right before the second
        // click instead of reusing the list found above.
        var editATask = cut.InvokeAsync(() => cut.FindAll(".action-buttons .btn-outline-secondary")[0].Click());
        await Task.Delay(50);
        await cut.InvokeAsync(() => cut.FindAll(".action-buttons .btn-outline-secondary")[1].Click());

        cut.WaitForAssertion(() =>
        {
            cut.Find("input[type=number]").GetAttribute("value").Should().Be("9",
                "the dialog must show event B's data once B's (faster) response has been applied");
        }, TimeSpan.FromSeconds(10));

        releaseEventA.SetResult();
        await editATask;
        await Task.Delay(200);

        cut.Find("input[type=number]").GetAttribute("value").Should().Be("9",
            "event A's late, stale response must not overwrite event B's data once it finally arrives");
    }

    private static string ListJson(string id, DateTime occurrence, RecurrenceType recurrence, WeekDays recurrenceDays)
        => $$"""{"items":[{"id":"{{id}}","recipeId":null,"occurrence":"{{occurrence:yyyy-MM-ddTHH:mm:ss}}","portions":1,"recurrence":{{(int)recurrence}},"recurrenceDays":{{(int)recurrenceDays}}}]}""";

    // Both events occur on the same day, distinguished by portions instead of date: a one-day
    // offset between them breaks on the last day of any month, since the next occurrence would
    // then fall in the following month and never render alongside the first.
    private static string TwoItemListJson(DateTime today)
        => $$"""
        {"items":[
            {"id":"event-a","recipeId":null,"occurrence":"{{today:yyyy-MM-ddTHH:mm:ss}}","portions":1,"recurrence":0,"recurrenceDays":0},
            {"id":"event-b","recipeId":null,"occurrence":"{{today:yyyy-MM-ddTHH:mm:ss}}","portions":9,"recurrence":0,"recurrenceDays":0}
        ]}
        """;

    private static string EventJson(string id, string? recipeId, DateTime startDate, RecurrenceType recurrence, WeekDays recurrenceDays, int portions = 1)
        => $$"""{"id":"{{id}}","recipeId":{{(recipeId is null ? "null" : $"\"{recipeId}\"")}},"startDate":"{{startDate:yyyy-MM-ddTHH:mm:ss}}","timeOfDay":"18:00:00","portions":{{portions}},"recurrence":{{(int)recurrence}},"recurrenceDays":{{(int)recurrenceDays}}}""";

    private static DateTime FirstWeekdayOfMonth(int year, int month, DayOfWeek dayOfWeek)
    {
        var day = new DateTime(year, month, 1);
        while (day.DayOfWeek != dayOfWeek)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    private static DateTime PreviousMonday(DateTime day)
    {
        while (day.DayOfWeek != DayOfWeek.Monday)
        {
            day = day.AddDays(-1);
        }

        return day;
    }

    private static IElement WaitForDayCard(IRenderedComponent<Calendar> cut, DateTime day)
    {
        var dayHeading = day.ToString("dd. MMMM", System.Globalization.CultureInfo.CurrentCulture);
        IElement? found = null;
        cut.WaitForAssertion(() =>
        {
            found = null;
            foreach (var card in cut.FindAll(".day-card"))
            {
                if (card.TextContent.Contains(dayHeading))
                {
                    found = card;
                    break;
                }
            }

            found.Should().NotBeNull($"a day-card for {day:yyyy-MM-dd} must be rendered");
        }, TimeSpan.FromSeconds(10));

        return found!;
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

    private IRenderedComponent<Calendar> RenderCalendar(ApiClientTestFactory factory)
    {
        var navigationManager = new TestNavigationManager();
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<Calendar>>(NullLogger<Calendar>.Instance);
        _context.Services.AddSingleton<ILogger<CalendarEventDialog>>(NullLogger<CalendarEventDialog>.Instance);
        _context.Services.AddSingleton<NavigationManager>(navigationManager);
        _context.Services.AddSingleton(factory.Create());
        _context.Services.AddSingleton(new Mock<IRecipeService>(MockBehavior.Loose).Object);
        return _context.Render<Calendar>();
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(userId, "calendar-edit-test-user", isAdmin: false);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task CreateEventAsync(HttpClient client, DateTime startDate, WeekDays recurrenceDays, RecurrenceType recurrence = RecurrenceType.Weekly)
    {
        var response = await client.PostAsJsonAsync("api/calendar", new
        {
            recipeId = (string?)null,
            startDate,
            timeOfDay = new TimeSpan(18, 0, 0),
            portions = 1,
            recurrence,
            recurrenceDays
        });
        response.EnsureSuccessStatusCode();
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }
}
