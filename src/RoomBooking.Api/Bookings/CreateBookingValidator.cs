namespace RoomBooking.Api.Bookings;

/// <summary>
/// The input checks for a new booking (BOOK-01 to BOOK-05). Pure logic, no HTTP and
/// no database, so every check can be tested on its own. See D-013.
/// </summary>
public static class CreateBookingValidator
{
    /// <summary>
    /// Returns the errors per field, keyed by the JSON property name. Empty when the
    /// request is valid.
    /// </summary>
    public static Dictionary<string, string[]> Validate(CreateBookingRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.RoomId is null)
        {
            errors["roomId"] = ["RoomId is required."];
        }

        return errors;
    }
}
