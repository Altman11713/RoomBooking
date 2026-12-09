namespace RoomBooking.Api.Bookings;

/// <summary>
/// The body of <c>POST /bookings</c>. Every field is optional here so that a missing
/// field becomes a validation error on that field, not an unreadable body.
/// <c>Start</c> and <c>End</c> are strings so we can parse them strictly (D-014).
/// </summary>
public record CreateBookingRequest(int? RoomId, string? Start, string? End, string? BookedBy);
