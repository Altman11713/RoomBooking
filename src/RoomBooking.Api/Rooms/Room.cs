namespace RoomBooking.Api.Rooms;

/// <summary>A meeting room as stored in the database. The rooms are fixed: see <c>RoomBookingDbContext</c>.</summary>
public class Room
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>For information only; never checked.</summary>
    public int Capacity { get; set; }
}

/// <summary>A room as the API returns it.</summary>
public record RoomResponse(int Id, string Name, int Capacity)
{
    public static RoomResponse From(Room room) => new(room.Id, room.Name, room.Capacity);
}
