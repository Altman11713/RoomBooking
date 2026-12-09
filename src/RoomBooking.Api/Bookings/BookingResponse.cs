namespace RoomBooking.Api.Bookings;

/// <summary>A booking as the API returns it.</summary>
public record BookingResponse(
    Guid Id, int RoomId, DateTimeOffset Start, DateTimeOffset End, string BookedBy, DateTimeOffset CreatedAt)
{
    public static BookingResponse From(Booking booking) =>
        new(booking.Id, booking.RoomId, booking.Start, booking.End, booking.BookedBy, booking.CreatedAt);
}
