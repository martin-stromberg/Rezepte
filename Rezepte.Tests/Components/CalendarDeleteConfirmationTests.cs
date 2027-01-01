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
/// bUnit tests for the minimal safeguard added to <see cref="Calendar"/>'s <c>Delete</c> method
/// (scope item C): deleting an occurrence that belongs to a weekly recurring series must warn
/// the user that the whole series will be removed, not just the clicked day, because the data
/// model has no concept of a single-occurrence exception. Deleting a non-recurring event must
/// keep working without any extra confirmation.
/// </summary>
public sealed class CalendarDeleteConfirmationTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rezepte-calendar-delete-{Guid.NewGuid():N}.db"));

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
    /// Deleting an occurrence of a weekly series must ask for confirmation first; declining
    /// must leave the series untouched.
    /// </summary>
    [Fact]
    public async Task Delete_OfRecurringOccurrence_WhenDeclined_ShouldKeepTheSeries()
    {
        var today = DateTime.Today;
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, today, WeekDayFlagOf(today));

        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Find(".action-buttons .btn-outline-danger"));

        // Click() only dispatches the event and does not wait for the async handler to finish;
        // without awaiting ClickAsync(), this test would pass even if Delete() deleted the event
        // right after a declined confirmation, because the server request below could race ahead
        // of that handler. ClickAsync() awaits the handler's own Task, including the delete call
        // it would make if the confirmation check were missing.
        await cut.Find(".action-buttons .btn-outline-danger").ClickAsync(new());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        var fromLocal = DateTime.SpecifyKind(today, DateTimeKind.Unspecified);
        var toLocal = DateTime.SpecifyKind(today.AddDays(1), DateTimeKind.Unspecified);
        var response = await client.GetAsync($"api/calendar?from={Uri.EscapeDataString(fromLocal.ToString("o"))}&to={Uri.EscapeDataString(toLocal.ToString("o"))}");
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("\"recurrenceDays\"", "the series must still exist after declining the confirmation");
    }

    /// <summary>
    /// Deleting an occurrence of a weekly series must ask for confirmation first; accepting
    /// must delete the whole series, as before this safeguard was added.
    /// </summary>
    [Fact]
    public async Task Delete_OfRecurringOccurrence_WhenConfirmed_ShouldDeleteTheSeries()
    {
        var today = DateTime.Today;
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, today, WeekDayFlagOf(today));

        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Find(".action-buttons .btn-outline-danger"));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-danger").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        cut.WaitForAssertion(() => cut.FindAll(".event-item, .recipe-item").Should().BeEmpty(
            "confirming the warning must delete the series, since there is no single-occurrence deletion"), TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// Deleting a non-recurring event must not show any confirmation dialog at all.
    /// </summary>
    [Fact]
    public async Task Delete_OfNonRecurringEvent_ShouldNotAskForConfirmation()
    {
        var today = DateTime.Today;
        var client = CreateAuthenticatedClient();
        await CreateEventAsync(client, today, WeekDays.None, RecurrenceType.None);

        var cut = RenderCalendar(client);
        cut.WaitForAssertion(() => cut.Find(".action-buttons .btn-outline-danger"));

        await cut.InvokeAsync(() => cut.Find(".action-buttons .btn-outline-danger").Click());

        cut.WaitForAssertion(() => cut.FindAll(".event-item, .recipe-item").Should().BeEmpty(), TimeSpan.FromSeconds(10));
        _context.JSInterop.VerifyNotInvoke("confirm");
    }

    private static WeekDays WeekDayFlagOf(DateTime day) => day.DayOfWeek switch
    {
        DayOfWeek.Monday => WeekDays.Monday,
        DayOfWeek.Tuesday => WeekDays.Tuesday,
        DayOfWeek.Wednesday => WeekDays.Wednesday,
        DayOfWeek.Thursday => WeekDays.Thursday,
        DayOfWeek.Friday => WeekDays.Friday,
        DayOfWeek.Saturday => WeekDays.Saturday,
        _ => WeekDays.Sunday
    };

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
        var token = tokenService.CreateToken(userId, "calendar-delete-test-user", isAdmin: false);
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
