namespace RoomBooking.Api.Bookings;

/// <summary>
/// A new booking's input once it has passed every check: the times parsed and the
/// name trimmed. Produced by <see cref="CreateBookingValidator"/>.
/// </summary>
public record BookingInput(int RoomId, TimeRange Time, string BookedBy);
