namespace RoomBooking.Api.Bookings;

/// <summary>
/// A booking as stored in the database. Never returned by the API: see
/// <see cref="BookingResponse"/>. All times are stored in UTC.
/// </summary>
public class Booking
{
    public Guid Id { get; set; }

    public int RoomId { get; set; }

    public DateTimeOffset Start { get; set; }

    public DateTimeOffset End { get; set; }

    public required string BookedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
