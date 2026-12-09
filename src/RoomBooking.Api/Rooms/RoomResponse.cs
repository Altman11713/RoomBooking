namespace RoomBooking.Api.Rooms;

/// <summary>A room as the API returns it.</summary>
public record RoomResponse(int Id, string Name, int Capacity)
{
    public static RoomResponse From(Room room) => new(room.Id, room.Name, room.Capacity);
}
