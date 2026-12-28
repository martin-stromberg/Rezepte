using FluentAssertions;
using Moq;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Rezepte.Web.Services.DemoData;
using Xunit;

namespace Rezepte.Tests.Services.DemoData;

/// <summary>
/// Tests covering the happy-path call sequence of <see cref="DemoDataSeeder.SeedForUserAsync"/>.
/// </summary>
public class DemoDataSeederTests_Sequence
{
    /// <summary>
    /// Seed for user async should create five cookbooks.
    /// </summary>
    [Fact]
    public async Task SeedForUserAsync_WithDemoDataSource_CreatesFiveCookbooks()
    {
        const string userId = "user1";
        var mocks = DemoDataSeederMocks.CreateHappyPath();

        await mocks.Seeder.SeedForUserAsync(userId, CancellationToken.None);

        mocks.CookbookService.Verify(s => s.CreateAsync(userId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Exactly(5));
    }

    /// <summary>
    /// Seed for user async should create forty three recipes.
    /// </summary>
    [Fact]
    public async Task SeedForUserAsync_WithDemoDataSource_CreatesFortyThreeRecipes()
    {
        const string userId = "user2";
        var mocks = DemoDataSeederMocks.CreateHappyPath();

        await mocks.Seeder.SeedForUserAsync(userId, CancellationToken.None);

        mocks.RecipeService.Verify(s => s.CreateAsync(
            userId,
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            null,
            It.IsAny<int?>(),
            It.IsAny<IReadOnlyList<RecipeCreateStep>>(),
            It.IsAny<CancellationToken>()), Times.Exactly(43));
    }

    /// <summary>
    /// Seed for user async should create five calendar events, each dated within the current
    /// calendar month and never in the past, at four fixed points in the month: comfortably
    /// mid-month, with exactly five days left (the boundary where the old
    /// <c>AddDays(i + 1)</c> calculation still happened to stay in-month), with only two days
    /// left (where the old calculation would have spilled into the next month), and on the
    /// month's last day (where every event must fall on today itself).
    /// </summary>
    /// <param name="year">The fixed "today"'s year.</param>
    /// <param name="month">The fixed "today"'s month.</param>
    /// <param name="day">The fixed "today"'s day.</param>
    /// <param name="offset0">The expected day offset from "today" for the 1st event.</param>
    /// <param name="offset1">The expected day offset from "today" for the 2nd event.</param>
    /// <param name="offset2">The expected day offset from "today" for the 3rd event.</param>
    /// <param name="offset3">The expected day offset from "today" for the 4th event.</param>
    /// <param name="offset4">The expected day offset from "today" for the 5th event.</param>
    [Theory]
    [InlineData(2026, 6, 15, 1, 2, 3, 4, 5)] // mid-month: more than five days left
    [InlineData(2026, 6, 25, 1, 2, 3, 4, 5)] // exactly five days left
    [InlineData(2026, 6, 28, 1, 2, 1, 2, 1)] // two days left: wraps within the month instead of crossing into July
    [InlineData(2026, 6, 30, 0, 0, 0, 0, 0)] // last day of the month: every event falls on today
    public async Task SeedForUserAsync_WithDemoDataSource_CreatesFiveCalendarEvents(
        int year, int month, int day, int offset0, int offset1, int offset2, int offset3, int offset4)
    {
        const string userId = "user3";
        var today = new DateTime(year, month, day);
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(today, TimeSpan.Zero));
        var mocks = DemoDataSeederMocks.CreateHappyPath(timeProvider);
        var startDates = new List<DateTime>();
        mocks.CalendarService
            .Setup(s => s.CreateEventAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<int>(),
                It.IsAny<RecurrenceType>(),
                It.IsAny<WeekDays>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string?, DateTime, TimeSpan, int, RecurrenceType, WeekDays, CancellationToken>(
                (_, _, startDate, _, _, _, _, _) => startDates.Add(startDate))
            .ReturnsAsync((true, null, new CalendarEvent()));

        await mocks.Seeder.SeedForUserAsync(userId, CancellationToken.None);

        var expectedDates = new[] { offset0, offset1, offset2, offset3, offset4 }.Select(offset => today.AddDays(offset)).ToList();
        startDates.Should().Equal(expectedDates);
        startDates.Should().OnlyContain(date => date.Year == today.Year && date.Month == today.Month,
            "events must stay within the current month so they remain visible in the calendar's default month view");
        startDates.Should().OnlyContain(date => date >= today, "events must not be seeded in the past");
        mocks.CalendarService.Verify(s => s.CreateEventAsync(
            userId,
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            TimeSpan.FromHours(18),
            It.IsAny<int>(),
            RecurrenceType.None,
            WeekDays.None,
            It.IsAny<CancellationToken>()), Times.Exactly(5));
    }

    /// <summary>
    /// Seed for user async should add ingredients to default shopping list.
    /// </summary>
    [Fact]
    public async Task SeedForUserAsync_WithDemoDataSource_AddsIngredientsToDefaultShoppingList()
    {
        const string userId = "user4";
        var mocks = DemoDataSeederMocks.CreateHappyPath();

        await mocks.Seeder.SeedForUserAsync(userId, CancellationToken.None);

        mocks.ShoppingListService.Verify(s => s.EnsureDefaultGroupAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        mocks.ShoppingListService.Verify(s => s.AddItemAsync(
            userId,
            "1",
            It.IsAny<decimal>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Exactly(6));
    }
}
