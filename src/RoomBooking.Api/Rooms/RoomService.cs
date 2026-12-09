using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Data;

namespace RoomBooking.Api.Rooms;

public class RoomService(RoomBookingDbContext db)
{
    /// <summary>All rooms, sorted by name (ROOM-01).</summary>
    public async Task<List<RoomResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var rooms = await db.Rooms.ToListAsync(cancellationToken);

        // Sorted in C#, because the spec asks for ordinal order and only C# guarantees
        // exactly that (D-023). Culture-aware sorting can differ: Danish puts "Aa" last.
        return [.. rooms.OrderBy(room => room.Name, StringComparer.Ordinal).Select(RoomResponse.From)];
    }
}
