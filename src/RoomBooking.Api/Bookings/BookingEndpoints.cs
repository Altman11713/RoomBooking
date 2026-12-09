using System.Diagnostics;

namespace RoomBooking.Api.Bookings;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings", CreateBookingAsync);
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
            RoomNotFound notFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Room not found",
                detail: $"Room {notFound.RoomId} does not exist."),
            _ => throw new UnreachableException($"Unknown result: {result}"),
        };
    }
}
