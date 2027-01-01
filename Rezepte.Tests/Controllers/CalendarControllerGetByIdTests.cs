using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// HTTP-level tests for the <c>GET api/calendar/{id}</c> endpoint added to
/// <see cref="Rezepte.Web.Controllers.CalendarController"/>, which <see cref="Rezepte.Web.Components.Pages.Calendar"/>'s
/// <c>Edit</c> relies on to fetch a recurring event's real, unexpanded <c>StartDate</c>.
/// </summary>
public sealed class CalendarControllerGetByIdTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rezepte-calendar-getbyid-{Guid.NewGuid():N}.db"));

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    /// <summary>
    /// Fetching an own event must return it with its unexpanded StartDate and other fields.
    /// </summary>
    [Fact]
    public async Task GetById_OfOwnEvent_ReturnsOkWithTheStoredFields()
    {
        var client = CreateAuthenticatedClient("owner-user");
        var startDate = new DateTime(2026, 5, 5);
        var eventId = await CreateEventAsync(client, startDate, new TimeSpan(18, 0, 0), RecurrenceType.Weekly, WeekDays.Tuesday);

        using var response = await client.GetAsync($"api/calendar/{eventId}");
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain($"\"startDate\":\"{startDate:yyyy-MM-dd}T00:00:00\"");
        body.Should().Contain("\"recurrence\":1");
        body.Should().Contain("\"recurrenceDays\":2");
    }

    /// <summary>
    /// Fetching another user's event must return not found, the same as for an unknown id, so
    /// the response cannot be used to distinguish "exists but is not mine" from "does not exist".
    /// </summary>
    [Fact]
    public async Task GetById_OfAnotherUsersEvent_ReturnsNotFound()
    {
        var ownerClient = CreateAuthenticatedClient("owner-user");
        var eventId = await CreateEventAsync(ownerClient, DateTime.Today, new TimeSpan(18, 0, 0), RecurrenceType.None, WeekDays.None);
        var attackerClient = CreateAuthenticatedClient("attacker-user");

        using var response = await attackerClient.GetAsync($"api/calendar/{eventId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Fetching an unknown event id must return not found.
    /// </summary>
    [Fact]
    public async Task GetById_OfUnknownEvent_ReturnsNotFound()
    {
        var client = CreateAuthenticatedClient("owner-user");

        using var response = await client.GetAsync($"api/calendar/{Guid.NewGuid():N}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Fetching an event without authentication must return unauthorized.
    /// </summary>
    [Fact]
    public async Task GetById_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateAnonymousClient();

        using var response = await client.GetAsync($"api/calendar/{Guid.NewGuid():N}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private HttpClient CreateAuthenticatedClient(string userNamePrefix)
    {
        var userId = $"{userNamePrefix}-{Guid.NewGuid():N}";
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(userId, userNamePrefix, isAdmin: false);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<string> CreateEventAsync(HttpClient client, DateTime startDate, TimeSpan timeOfDay, RecurrenceType recurrence, WeekDays recurrenceDays)
    {
        var response = await client.PostAsJsonAsync("api/calendar", new
        {
            recipeId = (string?)null,
            startDate,
            timeOfDay,
            portions = 1,
            recurrence,
            recurrenceDays
        });
        var body = await response.Content.ReadAsStringAsync();
        response.EnsureSuccessStatusCode();
        using var document = System.Text.Json.JsonDocument.Parse(body);
        return document.RootElement.GetProperty("id").GetString()!;
    }
}
