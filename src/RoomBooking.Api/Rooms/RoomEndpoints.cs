namespace RoomBooking.Api.Rooms;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/rooms", ListRoomsAsync);
        return app;
    }

    private static async Task<IResult> ListRoomsAsync(RoomService rooms, CancellationToken cancellationToken) =>
        Results.Ok(await rooms.ListAsync(cancellationToken));
}
