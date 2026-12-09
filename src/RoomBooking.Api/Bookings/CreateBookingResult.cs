namespace RoomBooking.Api.Bookings;

/// <summary>
/// What <see cref="BookingService.CreateAsync"/> can end in. The service knows nothing
/// about HTTP; the endpoint turns each outcome into a response (D-019).
/// </summary>
public abstract record CreateBookingResult;

/// <summary>The booking was stored.</summary>
public sealed record BookingCreated(BookingResponse Booking) : CreateBookingResult;

/// <summary>The input broke one or more of BOOK-01 to BOOK-05.</summary>
public sealed record BookingInvalid(Dictionary<string, string[]> Errors) : CreateBookingResult;

/// <summary>The input was valid, but no room has that id (BOOK-06).</summary>
public sealed record RoomNotFound(int RoomId) : CreateBookingResult;

/// <summary>The time overlaps another booking for the same room (BOOK-07).</summary>
public sealed record BookingConflict(int RoomId) : CreateBookingResult;
