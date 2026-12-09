namespace RoomBooking.Api.Bookings;

/// <summary>A booking as stored in the database. Times are stored in UTC.</summary>
public class Booking
{
    public Guid Id { get; set; }

    public int RoomId { get; set; }

    public DateTimeOffset Start { get; set; }

    public DateTimeOffset End { get; set; }

    public required string BookedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Not stored: worked out from Start and End when needed.
    public TimeRange Time => new(Start, End);
}

/// <summary>
/// The body of <c>POST /bookings</c>. Every field may be missing, so that a missing field
/// becomes an error on that field. Times are strings, so we can check them strictly (D-014).
/// </summary>
public record CreateBookingRequest(int? RoomId, string? Start, string? End, string? BookedBy);

/// <summary>
/// A booking as the API returns it. Times are UTC <c>DateTime</c>s, which JSON writes with a
/// <c>Z</c>, such as <c>2026-12-10T09:00:00Z</c> (BOOK-10, D-027).
/// </summary>
public record BookingResponse(Guid Id, int RoomId, DateTime Start, DateTime End, string BookedBy, DateTime CreatedAt)
{
    public static BookingResponse From(Booking booking) => new(
        booking.Id,
        booking.RoomId,
        booking.Start.UtcDateTime,
        booking.End.UtcDateTime,
        booking.BookedBy,
        booking.CreatedAt.UtcDateTime);
}
