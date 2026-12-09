namespace RoomBooking.Api.Bookings;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings", CreateBooking);
        return app;
    }

    // A body that can't be read never gets here: the framework answers 400 first (BOOK-15).
    // TimeProvider comes from dependency injection, so tests can fix the clock.
    private static IResult CreateBooking(CreateBookingRequest request, TimeProvider time)
    {
        var errors = CreateBookingValidator.Validate(request, time.GetUtcNow());
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // Temporary until step 3 of the build order stores bookings. No test checks this.
        return Results.Problem(statusCode: StatusCodes.Status501NotImplemented, title: "Saving bookings is not built yet");
    }
}
