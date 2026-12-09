using System.Globalization;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Unit;

public class TimeRangeTests
{
    // Acceptance cases 3 to 7: each new range shares some time with booking A (09:00–10:00Z).
    [Theory]
    [Trait("Spec", "BOOK-07")]
    [InlineData("09:30", "10:30")] // overlaps the end of A
    [InlineData("08:30", "09:30")] // overlaps the start of A
    [InlineData("09:15", "09:45")] // inside A
    [InlineData("08:30", "10:30")] // covers all of A
    [InlineData("09:00", "10:00")] // exactly the same as A
    public void Overlaps_RangesShareTime_ReturnsTrue(string start, string end)
    {
        var bookingA = Range("09:00", "10:00");
        var newRange = Range(start, end);

        var newOverlapsA = newRange.Overlaps(bookingA);
        var aOverlapsNew = bookingA.Overlaps(newRange);

        Assert.True(newOverlapsA);
        Assert.True(aOverlapsNew);
    }

    [Fact]
    [Trait("Spec", "BOOK-07")]
    public void Overlaps_RangesApart_ReturnsFalse()
    {
        var bookingA = Range("09:00", "10:00");
        var laterRange = Range("11:00", "12:00");

        var laterOverlapsA = laterRange.Overlaps(bookingA);
        var aOverlapsLater = bookingA.Overlaps(laterRange);

        Assert.False(laterOverlapsA);
        Assert.False(aOverlapsLater);
    }

    // Acceptance cases 1 and 2: the new range starts when A ends, or ends when A starts.
    [Theory]
    [Trait("Spec", "BOOK-08")]
    [InlineData("10:00", "11:00")] // starts exactly when A ends
    [InlineData("08:00", "09:00")] // ends exactly when A starts
    public void Overlaps_RangesBackToBack_ReturnsFalse(string start, string end)
    {
        var bookingA = Range("09:00", "10:00");
        var newRange = Range(start, end);

        var newOverlapsA = newRange.Overlaps(bookingA);
        var aOverlapsNew = bookingA.Overlaps(newRange);

        Assert.False(newOverlapsA);
        Assert.False(aOverlapsNew);
    }

    // Builds a range on 2026-12-10 in UTC from times like "09:30".
    private static TimeRange Range(string start, string end) =>
        new(At(start), At(end));

    private static DateTimeOffset At(string time) =>
        DateTimeOffset.Parse($"2026-12-10T{time}:00Z", CultureInfo.InvariantCulture);
}
