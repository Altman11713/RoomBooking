namespace RoomBooking.Api.Rooms;

/// <summary>
/// A meeting room as stored in the database. Rooms are fixed and seeded at startup;
/// see <c>RoomBookingDbContext</c>.
/// </summary>
public class Room
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>For information only; never checked.</summary>
    public int Capacity { get; set; }
}
