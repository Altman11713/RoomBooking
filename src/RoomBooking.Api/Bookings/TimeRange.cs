namespace RoomBooking.Api.Bookings;

/// <summary>
/// A period of time from <see cref="Start"/> up to, but not including, <see cref="End"/>:
/// a half-open range, <c>[Start, End)</c>. See D-001.
/// </summary>
public readonly record struct TimeRange(DateTimeOffset Start, DateTimeOffset End)
{
    /// <summary>
    /// True when the two ranges share any moment. Ranges that only touch, where one
    /// ends exactly when the other starts, don't overlap (BOOK-08).
    /// This is the only place the overlap check exists (BOOK-07).
    /// </summary>
    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;
}
