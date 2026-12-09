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

// The summaries of these two records show in Swagger, so rule and decision numbers go
// in comments like this one. Every field of the request may be missing, so a missing
// field becomes an error on that field; times are strings, so they can be checked
// strictly (D-014). Response times are UTC DateTimes, which JSON writes with a Z (BOOK-10, D-027).

/// <summary>A new booking. Times are ISO 8601 with an offset, such as 2026-12-10T10:00:00+01:00.</summary>
public record CreateBookingRequest(int? RoomId, string? Start, string? End, string? BookedBy);

/// <summary>A booking. Times are in UTC, such as 2026-12-10T09:00:00Z.</summary>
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
