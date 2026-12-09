namespace RoomBooking.Api.Bookings;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings", CreateBooking);
        return app;
    }

    // A body that can't be read never gets here: the framework answers 400 first (BOOK-15).
    private static IResult CreateBooking(CreateBookingRequest request) =>
        // Temporary until step 3 of the build order stores bookings. No test checks this.
        Results.Problem(statusCode: StatusCodes.Status501NotImplemented, title: "Saving bookings is not built yet");
}
