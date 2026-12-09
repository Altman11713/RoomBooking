using System.Diagnostics;

namespace RoomBooking.Api.Bookings;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings", CreateBookingAsync);

        // {id:guid}: an id that isn't a Guid doesn't match the route, so it gets 404 (BOOK-14).
        app.MapGet("/bookings/{id:guid}", GetBookingAsync);

        // Lives with the bookings: it returns bookings and uses BookingService.
        app.MapGet("/rooms/{roomId:int}/bookings", ListRoomBookingsAsync);

        app.MapDelete("/bookings/{id:guid}", CancelBookingAsync);
        return app;
    }

    // A body that can't be read never gets here: the framework answers 400 first (BOOK-15).
    private static async Task<IResult> CreateBookingAsync(
        CreateBookingRequest request, BookingService bookings, CancellationToken cancellationToken)
    {
        var result = await bookings.CreateAsync(request, cancellationToken);

        return result switch
        {
            BookingCreated created => Results.Created($"/bookings/{created.Booking.Id}", created.Booking),
            BookingInvalid invalid => Results.ValidationProblem(invalid.Errors),
            RoomNotFound notFound => RoomNotFoundProblem(notFound.RoomId),
            BookingConflict conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Booking conflict",
                detail: $"Room {conflict.RoomId} is already booked for part of this time."),
            _ => throw new UnreachableException($"Unknown result: {result}"),
        };
    }

    private static async Task<IResult> GetBookingAsync(
        Guid id, BookingService bookings, CancellationToken cancellationToken)
    {
        var booking = await bookings.GetAsync(id, cancellationToken);

        return booking is null ? BookingNotFoundProblem(id) : Results.Ok(booking);
    }

    private static async Task<IResult> ListRoomBookingsAsync(
        int roomId, BookingService bookings, CancellationToken cancellationToken)
    {
        var roomBookings = await bookings.ListForRoomAsync(roomId, cancellationToken);

        return roomBookings is null ? RoomNotFoundProblem(roomId) : Results.Ok(roomBookings);
    }

    private static async Task<IResult> CancelBookingAsync(
        Guid id, BookingService bookings, CancellationToken cancellationToken)
    {
        var cancelled = await bookings.CancelAsync(id, cancellationToken);

        return cancelled ? Results.NoContent() : BookingNotFoundProblem(id);
    }

    // The same 404 for reading a booking (BOOK-14) and cancelling one (CANCEL-02).
    private static IResult BookingNotFoundProblem(Guid id) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Booking not found",
            detail: $"Booking {id} does not exist.");

    // The same 404 for creating a booking (BOOK-06) and listing a room's bookings (LIST-02).
    private static IResult RoomNotFoundProblem(int roomId) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Room not found",
            detail: $"Room {roomId} does not exist.");
}
