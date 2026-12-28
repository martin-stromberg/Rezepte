using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Tests.ViewModels;
using Rezepte.Web;
using Rezepte.Web.Components.Shared;
using Rezepte.Web.Entities;
using Rezepte.Web.Models;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// bUnit tests for <see cref="CalendarEventDialog"/> covering the usability-review findings
/// that were pre-existing, but outside the originally changed diff: a changed recipe
/// assignment was not sent on update, the weekly recurrence toggle had no effect on the
/// persisted recurrence type, the weekday checkboxes rendered unlocalized English enum names,
/// and the time-of-day label text was not associated with its radio button.
/// </summary>
public sealed class CalendarEventDialogTests : IDisposable
{
    private readonly BunitContext _context = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CalendarEventDialogTests"/> class.
    /// </summary>
    public CalendarEventDialogTests()
    {
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<CalendarEventDialog>>(NullLogger<CalendarEventDialog>.Instance);
    }

    /// <inheritdoc />
    public void Dispose() => _context.Dispose();

    /// <summary>
    /// Changing the assigned recipe of an existing event and saving must send the new recipe
    /// id to the server; before the fix, <c>UpdateDto</c> had no <c>RecipeId</c> field at all.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InEditMode_ShouldSendTheChangedRecipeId()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, """{"id":"recipe-old","title":"Alt","description":null,"imageUrl":null}""");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var initialEvent = new CalendarEventDto("event-1", "recipe-old", DateTime.Today, new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find(".input-group input"));

        await cut.InvokeAsync(() => cut.Find(".input-group input").Change("recipe-new"));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        var putRequest = factory.Requests.Single(r => r.Method == HttpMethod.Put);
        var body = await putRequest.Content!.ReadAsStringAsync();
        body.Should().Contain("\"recipeId\":\"recipe-new\"");
    }

    /// <summary>
    /// Checking the "repeat weekly" toggle and a weekday, then saving a new event, must send
    /// a Weekly recurrence; before the fix, no UI element ever set <c>form.Recurrence</c> away
    /// from <c>RecurrenceType.None</c>, so the weekday selection was silently ignored by the
    /// server-side occurrence expansion.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InCreateMode_WithWeeklyToggleChecked_ShouldSendWeeklyRecurrence()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(true));
        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[0].Change(true)); // Monday, the first WeekDays flag
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Post), TimeSpan.FromSeconds(5));
        var postRequest = factory.Requests.First(r => r.Method == HttpMethod.Post && r.RequestUri!.AbsolutePath == "/api/calendar");
        var body = await postRequest.Content!.ReadAsStringAsync();
        body.Should().Contain("\"recurrence\":1", "RecurrenceType.Weekly must be sent once the toggle is checked");
        body.Should().Contain("\"recurrenceDays\":1", "WeekDays.Monday must still be sent as before");
    }

    /// <summary>
    /// Checking "repeat weekly" without selecting any weekday must show an error and must not
    /// submit; before the fix, this silently created a single, non-recurring event.
    /// </summary>
    [Fact]
    public async Task SubmitForm_WithWeeklyToggleCheckedAndNoWeekDaySelected_ShouldShowErrorAndNotSubmit()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(true));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        // The exact, hardcoded message, not just "some error" and not a lookup of the same
        // resx key the component itself uses: either of those would not catch the code
        // assigning the wrong (but still existing) message to this branch.
        cut.Find(".alert-danger").TextContent.Should().Be("Bitte mindestens einen Wochentag auswählen, wenn „Wöchentlich wiederholen\" aktiviert ist.");
        factory.Requests.Should().BeEmpty("no request may be sent while the form is in an invalid state");
    }

    /// <summary>
    /// While "Wöchentlich wiederholen" is unchecked when creating a new event, the weekday
    /// checkboxes must be disabled, so the user cannot get into the inconsistent state of having
    /// weekdays checked that have no effect; before this fix, the checkboxes stayed enabled and
    /// any leftover check mark was silently ignored on save.
    /// </summary>
    [Fact]
    public void Render_InCreateMode_WhenWeeklyToggleIsUnchecked_WeekDayCheckboxesShouldBeDisabled()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        cut.FindAll(".form-check-inline input").Should().OnlyContain(input => input.HasAttribute("disabled"));
    }

    /// <summary>
    /// Checking "Wöchentlich wiederholen" when creating a new event must re-enable the weekday
    /// checkboxes.
    /// </summary>
    [Fact]
    public async Task Render_InCreateMode_WhenWeeklyToggleIsChecked_WeekDayCheckboxesShouldBeEnabled()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(true));

        cut.FindAll(".form-check-inline input").Should().OnlyContain(input => !input.HasAttribute("disabled"));
    }

    /// <summary>
    /// Editing an existing, non-recurring event must also show the weekday checkboxes disabled
    /// while "Wöchentlich wiederholen" is unchecked.
    /// </summary>
    [Fact]
    public void Render_InEditMode_WhenWeeklyToggleIsUnchecked_WeekDayCheckboxesShouldBeDisabled()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var initialEvent = new CalendarEventDto("event-1", null, DateTime.Today, new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        cut.FindAll(".form-check-inline input").Should().OnlyContain(input => input.HasAttribute("disabled"));
    }

    /// <summary>
    /// Editing an existing weekly series must show the weekday checkboxes enabled.
    /// </summary>
    [Fact]
    public void Render_InEditMode_WhenWeeklyToggleIsChecked_WeekDayCheckboxesShouldBeEnabled()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var initialEvent = new CalendarEventDto("event-1", null, DateTime.Today, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Monday);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        cut.FindAll(".form-check-inline input").Should().OnlyContain(input => !input.HasAttribute("disabled"));
    }

    /// <summary>
    /// The weekday checkboxes must show localized day names, not the raw English
    /// <see cref="WeekDays"/> enum identifiers.
    /// </summary>
    [Fact]
    public void Render_ShouldShowLocalizedWeekdayNames_NotRawEnglishEnumNames()
    {
        // GetWeekDayName reads CultureInfo.CurrentCulture; under invariant globalization or a
        // CI machine without full ICU data, the ambient culture may not be de-DE, so it must be
        // pinned explicitly for this test to be deterministic across environments.
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            var germanCulture = new System.Globalization.CultureInfo("de-DE");
            System.Globalization.CultureInfo.CurrentCulture = germanCulture;
            System.Globalization.CultureInfo.CurrentUICulture = germanCulture;

            var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
            var cut = RenderDialog(factory, editingId: null, initialEvent: null);

            // Only the label's visible text, not the whole markup: the checkbox's own "id"
            // attribute legitimately embeds the English WeekDays enum name (see "id"/"for"
            // wiring added for issue #287), and would otherwise cause a false positive here.
            var mondayLabel = cut.Find("label[for='weekDayMondayModal']");
            mondayLabel.TextContent.Should().Be("Montag");
            mondayLabel.TextContent.Should().NotBe("Monday");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = originalCulture;
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    /// <summary>
    /// Each time-of-day label must be associated with its radio button via "for"/"id", so a
    /// click on the label text selects the option.
    /// </summary>
    /// <param name="radioId">The expected id of the time-of-day radio button.</param>
    [Theory]
    [InlineData("periodMorningModal")]
    [InlineData("periodNoonModal")]
    [InlineData("periodEveningModal")]
    [InlineData("periodNightModal")]
    public void Render_ShouldLinkTageszeitLabelToItsRadioButton(string radioId)
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        var label = cut.Find($"label[for='{radioId}']");
        label.Should().NotBeNull();
        cut.Find($"#{radioId}").TagName.Should().BeEquivalentTo("input");
    }

    /// <summary>
    /// Saving an edit of a recurring event opened from a later, virtually expanded occurrence,
    /// without touching the date field, must keep sending the series' real <c>SeriesStartDate</c>;
    /// before the fix, the dialog always re-sent the displayed occurrence date as the new
    /// <c>StartDate</c>, silently moving the series start and losing earlier occurrences.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InEditModeWithUntouchedDate_ShouldSendTheSeriesStartDateNotTheDisplayedOccurrence()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        var putRequest = factory.Requests.Single(r => r.Method == HttpMethod.Put);
        var body = await putRequest.Content!.ReadAsStringAsync();
        body.Should().Contain($"\"startDate\":\"{seriesStartDate:yyyy-MM-dd}T00:00:00\"");
        body.Should().NotContain($"\"startDate\":\"{displayedOccurrence:yyyy-MM-dd}T00:00:00\"");
    }

    /// <summary>
    /// If the user deliberately changes the date field of a weekly series and confirms the
    /// resulting warning, the newly entered date must be sent as the start date, not the
    /// series' original start date.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InEditModeWithChangedDate_WhenConfirmed_ShouldSendTheNewlyEnteredDate()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var userChosenDate = new DateTime(2026, 6, 16);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("input[type=date]").Change(userChosenDate.ToString("yyyy-MM-dd")));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        var putRequest = factory.Requests.Single(r => r.Method == HttpMethod.Put);
        var body = await putRequest.Content!.ReadAsStringAsync();
        body.Should().Contain($"\"startDate\":\"{userChosenDate:yyyy-MM-dd}T00:00:00\"");
    }

    /// <summary>
    /// If the user deliberately changes the date field of a weekly series but declines the
    /// resulting warning, the dialog must not save, so the series' earlier occurrences are not
    /// silently dropped.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InEditModeWithChangedDate_WhenDeclined_ShouldNotSave()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var userChosenDate = new DateTime(2026, 6, 16);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("input[type=date]").Change(userChosenDate.ToString("yyyy-MM-dd")));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        factory.Requests.Should().BeEmpty("declining the warning must leave the dialog open and unsaved");
    }

    /// <summary>
    /// Changing the date of an event that is not part of a weekly series must save immediately,
    /// without any confirmation, because there is no series start that could be moved.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InEditModeWithChangedDate_ForANonRecurringEvent_ShouldNotAskForConfirmation()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var userChosenDate = new DateTime(2026, 6, 16);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("input[type=date]").Change(userChosenDate.ToString("yyyy-MM-dd")));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        _context.JSInterop.VerifyNotInvoke("confirm");
    }

    /// <summary>
    /// Turning off "Wöchentlich wiederholen" for a later occurrence of a series, without
    /// otherwise touching the date field, ends the series - which GetOccurrencesAsync would
    /// otherwise keep recomputing from scratch, silently dropping its earlier occurrences - so
    /// it must ask for confirmation first; once confirmed, it must send the displayed
    /// occurrence's date, not the series' original start date. Before the fix for the date-change
    /// case, the date field being "unchanged" always sent the series start, even though the
    /// event is no longer part of any series, silently moving the saved single event away from
    /// the occurrence the user was looking at.
    /// </summary>
    [Fact]
    public async Task SubmitForm_WhenWeeklyToggleIsTurnedOff_ShouldAskForConfirmationAndSendTheDisplayedDateNotTheSeriesStartDate()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(false));
        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[1].Change(false)); // Tuesday, pre-selected by InitialEvent
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        var putRequest = factory.Requests.Single(r => r.Method == HttpMethod.Put);
        var body = await putRequest.Content!.ReadAsStringAsync();
        body.Should().Contain($"\"startDate\":\"{displayedOccurrence:yyyy-MM-dd}T00:00:00\"",
            "the occurrence the user was looking at, not the series start, must become the single event's date");
        body.Should().NotContain($"\"startDate\":\"{seriesStartDate:yyyy-MM-dd}T00:00:00\"");
        body.Should().Contain("\"recurrence\":0", "RecurrenceType.None must be sent once the toggle is unchecked");
    }

    /// <summary>
    /// Declining the confirmation after turning off "Wöchentlich wiederholen" must leave the
    /// series intact: nothing may be saved.
    /// </summary>
    [Fact]
    public async Task SubmitForm_WhenWeeklyToggleIsTurnedOff_WhenDeclined_ShouldNotSave()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(false));
        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[1].Change(false)); // Tuesday, pre-selected by InitialEvent
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        factory.Requests.Should().BeEmpty("declining the warning must leave the series unchanged and unsaved");
    }

    /// <summary>
    /// Changing only the selected weekdays of an existing weekly series (leaving the date and
    /// the "Wöchentlich wiederholen" toggle untouched) must also warn before saving, because
    /// GetOccurrencesAsync recomputes all occurrences from the current weekday selection, so a
    /// changed selection silently drops the earlier occurrences that no longer match it.
    /// </summary>
    [Fact]
    public async Task SubmitForm_WhenOnlyTheWeekDaySelectionChanges_ShouldAskForConfirmation()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=date]"));

        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[1].Change(false)); // Tuesday, pre-selected by InitialEvent
        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[3].Change(true)); // Thursday, newly added
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        _context.JSInterop.VerifyInvoke("confirm", 1);
        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        var putRequest = factory.Requests.Single(r => r.Method == HttpMethod.Put);
        var body = await putRequest.Content!.ReadAsStringAsync();
        body.Should().Contain("\"recurrenceDays\":8", "WeekDays.Thursday must be sent once confirmed");
    }

    /// <summary>
    /// Saving an existing weekly series without changing the date, the weekly toggle, or the
    /// weekday selection - e.g. only changing the portions or the assigned recipe - must not
    /// ask for confirmation at all.
    /// </summary>
    [Fact]
    public async Task SubmitForm_WhenNothingSeriesAffectingChanges_ShouldNotAskForConfirmation()
    {
        var factory = new ApiClientTestFactory(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var seriesStartDate = new DateTime(2026, 5, 5);
        var displayedOccurrence = new DateTime(2026, 6, 9);
        var initialEvent = new CalendarEventDto(
            "event-1", null, displayedOccurrence, new TimeSpan(18, 0, 0), 1, RecurrenceType.Weekly, WeekDays.Tuesday, seriesStartDate);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=number]"));

        await cut.InvokeAsync(() => cut.Find("input[type=number]").Change("3"));
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Put), TimeSpan.FromSeconds(5));
        _context.JSInterop.VerifyNotInvoke("confirm");
    }

    /// <summary>
    /// A brand-new event (no <see cref="CalendarEventDialog.EditingId"/>) must never ask for a
    /// series-affecting-change confirmation, regardless of which weekday or recurrence options
    /// are chosen, because there is no existing series to affect.
    /// </summary>
    [Fact]
    public async Task SubmitForm_InCreateMode_ShouldNeverAskForConfirmation()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var cut = RenderDialog(factory, editingId: null, initialEvent: null);

        await cut.InvokeAsync(() => cut.Find("#repeatWeeklyModal").Change(true));
        await cut.InvokeAsync(() => cut.FindAll(".form-check-inline input")[0].Change(true)); // Monday, the first WeekDays flag
        await cut.InvokeAsync(() => cut.Find("button.btn-primary").Click());

        cut.WaitForAssertion(() => factory.Requests.Should().Contain(r => r.Method == HttpMethod.Post), TimeSpan.FromSeconds(5));
        _context.JSInterop.VerifyNotInvoke("confirm");
    }

    /// <summary>
    /// A parameter re-render with the exact same <c>InitialEvent</c> instance (as happens when
    /// the parent re-renders after a click handler that discarded a stale response, without
    /// actually changing which event this dialog edits) must not reset form fields the user has
    /// already edited; before the fix, <c>OnParametersSetAsync</c> unconditionally re-applied
    /// <c>InitialEvent</c> to the form on every call.
    /// </summary>
    [Fact]
    public async Task OnParametersSet_CalledAgainWithTheSameInitialEvent_ShouldNotResetUserEdits()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var initialEvent = new CalendarEventDto("event-1", null, DateTime.Today, new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);
        var cut = RenderDialog(factory, editingId: "event-1", initialEvent: initialEvent);
        cut.WaitForAssertion(() => cut.Find("input[type=number]"));

        await cut.InvokeAsync(() => cut.Find("input[type=number]").Change("7"));

        await cut.InvokeAsync(() => cut.Render(parameters => parameters
            .Add(p => p.Modal, true)
            .Add(p => p.EditingId, "event-1")
            .Add(p => p.InitialEvent, initialEvent)));

        cut.Find("input[type=number]").GetAttribute("value").Should().Be("7",
            "a parameter re-render with the unchanged InitialEvent must not wipe out the user's edit");
    }

    /// <summary>
    /// A slow recipe-preview response for an event that is no longer shown (because a different
    /// event was opened in the same dialog instance before that response arrived) must not
    /// overwrite the preview already shown for the newer event; before the fix, nothing checked
    /// whether the dialog's parameters had since moved on.
    /// </summary>
    [Fact]
    public async Task OnParametersSet_WhenInitialEventChangesWhileThePreviousPreviewIsStillLoading_ShouldKeepTheNewerPreview()
    {
        var releaseRecipeAPreview = new TaskCompletionSource();
        var factory = new ApiClientTestFactory(async request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/recipes/recipe-a")
            {
                await releaseRecipeAPreview.Task;
                return ApiClientTestFactory.Json(HttpStatusCode.OK, """{"id":"recipe-a","title":"Rezept A","description":null,"imageUrl":null}""");
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/recipes/recipe-b")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, """{"id":"recipe-b","title":"Rezept B","description":null,"imageUrl":null}""");
            }

            return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
        });
        var eventA = new CalendarEventDto("event-a", "recipe-a", DateTime.Today, new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);
        var eventB = new CalendarEventDto("event-b", "recipe-b", DateTime.Today.AddDays(1), new TimeSpan(18, 0, 0), 1, RecurrenceType.None, WeekDays.None);

        var cut = RenderDialog(factory, editingId: "event-a", initialEvent: eventA);

        await cut.InvokeAsync(() => cut.Render(parameters => parameters
            .Add(p => p.Modal, true)
            .Add(p => p.EditingId, "event-b")
            .Add(p => p.InitialEvent, eventB)));

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Rezept B"));

        releaseRecipeAPreview.SetResult();
        await Task.Delay(200);

        cut.Markup.Should().Contain("Rezept B", "event B's preview must still be shown");
        cut.Markup.Should().NotContain("Rezept A", "event A's stale, late preview must not overwrite event B's already-shown preview");
    }

    private IRenderedComponent<CalendarEventDialog> RenderDialog(ApiClientTestFactory factory, string? editingId, CalendarEventDto? initialEvent)
    {
        _context.Services.AddSingleton(factory.Create());
        _context.Services.AddSingleton(new Mock<IRecipeService>(MockBehavior.Loose).Object);
        return _context.Render<CalendarEventDialog>(parameters => parameters
            .Add(p => p.Modal, true)
            .Add(p => p.EditingId, editingId)
            .Add(p => p.InitialEvent, initialEvent));
    }
}
