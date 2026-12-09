using System.Diagnostics;

using Microsoft.AspNetCore.Http.HttpResults;

namespace RoomBooking.Api.Bookings;

// The endpoints return typed results, so the OpenAPI document (and Swagger) shows each
// response and its shape. A problem result has no fixed status code, so each route also
// lists the problem codes it can give with ProducesProblem. See D-026.
public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings", CreateBookingAsync)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // {id:guid}: an id that isn't a Guid doesn't match the route, so it gets 404 (BOOK-14).
        app.MapGet("/bookings/{id:guid}", GetBookingAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Lives with the bookings: it returns bookings and uses BookingService.
        app.MapGet("/rooms/{roomId:int}/bookings", ListRoomBookingsAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapDelete("/bookings/{id:guid}", CancelBookingAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    // A body that can't be read never gets here: the framework answers 400 first (BOOK-15).
    private static async Task<Results<Created<BookingResponse>, ValidationProblem, ProblemHttpResult>> CreateBookingAsync(
        CreateBookingRequest request, BookingService bookings, CancellationToken cancellationToken)
    {
        var result = await bookings.CreateAsync(request, cancellationToken);

        return result switch
        {
            BookingCreated created => TypedResults.Created($"/bookings/{created.Booking.Id}", created.Booking),
            BookingInvalid invalid => TypedResults.ValidationProblem(invalid.Errors),
            RoomNotFound notFound => RoomNotFoundProblem(notFound.RoomId),
            BookingConflict conflict => TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Booking conflict",
                detail: $"Room {conflict.RoomId} is already booked for part of this time."),
            _ => throw new UnreachableException($"Unknown result: {result}"),
        };
    }

    private static async Task<Results<Ok<BookingResponse>, ProblemHttpResult>> GetBookingAsync(
        Guid id, BookingService bookings, CancellationToken cancellationToken)
    {
        var booking = await bookings.GetAsync(id, cancellationToken);

        return booking is null ? BookingNotFoundProblem(id) : TypedResults.Ok(booking);
    }

    private static async Task<Results<Ok<List<BookingResponse>>, ProblemHttpResult>> ListRoomBookingsAsync(
        int roomId, BookingService bookings, CancellationToken cancellationToken)
    {
        var roomBookings = await bookings.ListForRoomAsync(roomId, cancellationToken);

        return roomBookings is null ? RoomNotFoundProblem(roomId) : TypedResults.Ok(roomBookings);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> CancelBookingAsync(
        Guid id, BookingService bookings, CancellationToken cancellationToken)
    {
        var cancelled = await bookings.CancelAsync(id, cancellationToken);

        return cancelled ? TypedResults.NoContent() : BookingNotFoundProblem(id);
    }

    // The same 404 for reading a booking (BOOK-14) and cancelling one (CANCEL-02).
    private static ProblemHttpResult BookingNotFoundProblem(Guid id) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Booking not found",
            detail: $"Booking {id} does not exist.");

    // The same 404 for creating a booking (BOOK-06) and listing a room's bookings (LIST-02).
    private static ProblemHttpResult RoomNotFoundProblem(int roomId) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Room not found",
            detail: $"Room {roomId} does not exist.");
}
