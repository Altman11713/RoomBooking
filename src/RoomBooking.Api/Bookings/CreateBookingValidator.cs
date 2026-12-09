using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace RoomBooking.Api.Bookings;

/// <summary>
/// The input checks for a new booking (BOOK-01 to BOOK-05). Pure logic, no HTTP and
/// no database, so every check can be tested on its own. See D-013.
/// </summary>
public static class CreateBookingValidator
{
    private const int MaxBookedByLength = 100;

    // Times are checked in two layers (BOOK-03, "How times work" in the spec, D-016).
    //
    // 1. The shape, character by character: yyyy-MM-ddTHH:mm:ss, then optionally a point
    //    and one to seven digits (D-015), then Z or ±hh:mm. [0-9] rather than \d, which
    //    also matches other scripts' digits; \z rather than $, which allows a final newline.
    private static readonly Regex IsoTimeWithOffsetShape = new(
        @"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})\z",
        RegexOptions.CultureInvariant);

    // 2. The values: a real date and time, and an offset .NET can hold. This format
    //    alone is too lenient: zzz also accepts +0100, and .FFFFFFF accepts a bare point.
    private const string IsoFormatWithOffset = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz";

    /// <summary>
    /// Checks a new booking's input, like <c>int.TryParse</c>: true with the clean values
    /// in <paramref name="input"/>, or false with the errors per field in
    /// <paramref name="errors"/>, keyed by the JSON property name.
    /// </summary>
    public static bool TryValidate(
        CreateBookingRequest request,
        DateTimeOffset now,
        [NotNullWhen(true)] out BookingInput? input,
        out Dictionary<string, string[]> errors)
    {
        errors = [];

        if (request.RoomId is null)
        {
            errors["roomId"] = ["RoomId is required."];
        }

        var start = CheckTime(request.Start, "start", "Start", errors);
        var end = CheckTime(request.End, "end", "End", errors);

        // Only when both times could be read (BOOK-13). DateTimeOffset compares the
        // moments, so the offsets they were sent with don't matter.
        if (start is not null && end is not null && start >= end)
        {
            errors["end"] = ["End must be after start."];
        }

        // Only when the start could be read (BOOK-13). Starting exactly now is allowed.
        if (start is not null && start < now)
        {
            errors["start"] = ["Start must not be in the past."];
        }

        // Trim first, then measure: "  Florin " is a valid six-character name.
        var bookedBy = request.BookedBy?.Trim();
        if (string.IsNullOrEmpty(bookedBy))
        {
            errors["bookedBy"] = ["BookedBy is required."];
        }
        else if (bookedBy.Length > MaxBookedByLength)
        {
            errors["bookedBy"] = [$"BookedBy must be at most {MaxBookedByLength} characters."];
        }

        // No errors means every value is set. The patterns let the compiler see that too.
        if (errors.Count == 0
            && request.RoomId is int roomId
            && start is DateTimeOffset validStart
            && end is DateTimeOffset validEnd
            && bookedBy is not null)
        {
            input = new BookingInput(roomId, new TimeRange(validStart, validEnd), bookedBy);
            return true;
        }

        input = null;
        return false;
    }

    private static DateTimeOffset? CheckTime(
        string? value, string field, string label, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors[field] = [$"{label} is required."];
            return null;
        }

        if (!IsoTimeWithOffsetShape.IsMatch(value))
        {
            errors[field] = [$"{label} must be an ISO 8601 time with an offset, for example 2026-12-10T10:00:00+01:00."];
            return null;
        }

        // "Z" means UTC. Writing it as +00:00 lets one format read every time, so the
        // result never depends on the time zone of the machine the API runs on.
        var withNumericOffset = value.EndsWith('Z') ? string.Concat(value.AsSpan(0, value.Length - 1), "+00:00") : value;
        if (!DateTimeOffset.TryParseExact(
                withNumericOffset, IsoFormatWithOffset, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            errors[field] = [$"{label} must be an ISO 8601 time with an offset, for example 2026-12-10T10:00:00+01:00."];
            return null;
        }

        return time;
    }
}
