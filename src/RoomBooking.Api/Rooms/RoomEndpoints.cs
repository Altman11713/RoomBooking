using Microsoft.AspNetCore.Http.HttpResults;

namespace RoomBooking.Api.Rooms;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/rooms", ListRoomsAsync);
        return app;
    }

    // A typed result, so Swagger shows the shape of the list (D-026).
    private static async Task<Ok<List<RoomResponse>>> ListRoomsAsync(RoomService rooms, CancellationToken cancellationToken) =>
        TypedResults.Ok(await rooms.ListAsync(cancellationToken));
}
