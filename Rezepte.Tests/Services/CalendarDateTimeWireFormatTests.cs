using System;
using System.Globalization;
using FluentAssertions;
using Xunit;

namespace Rezepte.Tests.Services;

/// <summary>
/// Pins the wire-format contract that the calendar month-boundary fix in
/// <c>Calendar.razor</c> (LoadMonthAsync) relies on: the server stores and compares a naive
/// local wall-clock <see cref="DateTime"/> (Kind Unspecified), so the "from"/"to" query values
/// sent by the client must carry the literal wall-clock digits, not a value shifted by the
/// machine's UTC offset. <see cref="Rezepte.Tests.Components.CalendarPageDateTimeTests"/>
/// proves the end-to-end effect of this contract through the real ASP.NET Core query-string
/// model binder and the <c>Calendar</c> component.
/// </summary>
public class CalendarDateTimeWireFormatTests
{
    /// <summary>
    /// An unspecified-kind DateTime formatted with "o" carries no trailing "Z" or UTC offset.
    /// </summary>
    [Fact]
    public void RoundTripFormat_OfUnspecifiedKind_CarriesNoTimeZoneMarker()
    {
        var value = new DateTime(2026, 12, 31, 23, 30, 0, DateTimeKind.Unspecified);

        var text = value.ToString("o", CultureInfo.InvariantCulture);

        text.Should().Be("2026-12-31T23:30:00.0000000");
    }

    /// <summary>
    /// A local-kind DateTime formatted with "o" carries the machine's UTC offset, and converting
    /// it to UTC first shifts the formatted wall-clock digits. This is the exact transformation
    /// <c>LoadMonthAsync</c> used to apply before the fix, which is why a query built this way
    /// could fail to match the server's un-converted comparison near a month boundary.
    /// </summary>
    [Fact]
    public void ConvertingLocalToUniversalBeforeFormatting_ShiftsTheWallClockDigits()
    {
        var localOffset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 31));
        Assert.SkipWhen(localOffset == TimeSpan.Zero, "the shift is only observable when the machine's UTC offset is non-zero");

        var wallClock = new DateTime(2026, 12, 31, 23, 30, 0, DateTimeKind.Local);

        var shifted = wallClock.ToUniversalTime();

        shifted.TimeOfDay.Should().NotBe(wallClock.TimeOfDay,
            "ToUniversalTime() subtracts the UTC offset, which is exactly the bug: the server never converts, so the client must not either");
    }
}
