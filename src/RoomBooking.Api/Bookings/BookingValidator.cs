using System.Globalization;
using System.Text.RegularExpressions;

namespace RoomBooking.Api.Bookings;

/// <summary>The input checks for a new booking (BOOK-01 to BOOK-05, BOOK-13).</summary>
public static class BookingValidator
{
    // The exact shape the spec allows (BOOK-03): yyyy-MM-ddTHH:mm:ss, then optionally a
    // point and one to seven digits, then Z or ±hh:mm. [0-9] matches only 0 to 9, unlike
    // \d; \z means the very end, unlike $, which also allows a final newline (D-016).
    private static readonly Regex IsoTime = new(
        @"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})\z");

    /// <summary>
    /// Checks the request and, if it's valid, makes the new booking, with its id and
    /// createdAt, ready to store. Otherwise returns null and the errors per field. Every
    /// check runs, so the client sees every error at once (BOOK-13).
    /// </summary>
    public static (Booking? Booking, Dictionary<string, string[]> Errors) TryCreateBooking(
        CreateBookingRequest request, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.RoomId is null)
        {
            errors["roomId"] = ["RoomId is required."];
        }

        var hasStart = TryReadTime(request.Start, "start", "Start", errors, out var start);
        var hasEnd = TryReadTime(request.End, "end", "End", errors, out var end);

        if (hasStart && hasEnd && start >= end)
        {
            errors["end"] = ["End must be after start."];
        }

        // Starting exactly now is allowed.
        if (hasStart && start < now)
        {
            errors["start"] = ["Start must not be in the past."];
        }

        // Trim first, then measure: "  Florin " is a valid six-character name.
        var bookedBy = request.BookedBy?.Trim() ?? "";
        if (bookedBy.Length == 0)
        {
            errors["bookedBy"] = ["BookedBy is required."];
        }
        else if (bookedBy.Length > 100)
        {
            errors["bookedBy"] = ["BookedBy must be at most 100 characters."];
        }

        // With no errors, RoomId is always set; the second test just tells the compiler.
        if (errors.Count > 0 || request.RoomId is not int roomId)
        {
            return (null, errors);
        }

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            RoomId = roomId,
            Start = start.ToUniversalTime(),
            End = end.ToUniversalTime(),
            BookedBy = bookedBy,
            CreatedAt = now,
        };
        return (booking, errors);
    }

    // First the shape, then the values: TryParse refuses 30 February, hour 24 and offsets
    // beyond ±14:00, and reads Z as UTC on any machine.
    private static bool TryReadTime(
        string? value, string field, string label, Dictionary<string, string[]> errors, out DateTimeOffset time)
    {
        time = default;
        if (string.IsNullOrEmpty(value))
        {
            errors[field] = [$"{label} is required."];
            return false;
        }

        if (!IsoTime.IsMatch(value) || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, out time))
        {
            errors[field] = [$"{label} must be an ISO 8601 time with an offset, for example 2026-12-10T10:00:00+01:00."];
            return false;
        }

        return true;
    }
}
