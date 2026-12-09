using System.Net;
using System.Text;

namespace RoomBooking.Tests.Api;

/// <summary>The acceptance cases where a booking request is refused as invalid (400 or 415).</summary>
public class InvalidBookingTests : ApiTest
{
    // Case 12.
    [Fact]
    [Trait("Spec", "BOOK-01")]
    public async Task CreateBooking_NoRoomId_Returns400OnRoomId()
    {
        var response = await PostBookingAsync(new { start = At("10:00"), end = At("11:00"), bookedBy = "Anna" });

        await AssertErrorsOnAsync(response, "roomId");
    }

    // Cases 13 and 14.
    [Theory]
    [Trait("Spec", "BOOK-02")]
    [InlineData("10:00", "10:00")] // start and end are the same (case 13)
    [InlineData("11:00", "10:00")] // end before start (case 14)
    public async Task CreateBooking_EndNotAfterStart_Returns400OnEnd(string start, string end)
    {
        var response = await BookAsync(start, end);

        await AssertErrorsOnAsync(response, "end");
    }

    // Cases 15, 16, 17 and 47, plus other times the spec's format rules out.
    [Theory]
    [Trait("Spec", "BOOK-03")]
    [InlineData("2026-12-10T11:00:00")]            // no offset (case 15)
    [InlineData("tomorrow")]                       // not a time (case 16)
    [InlineData("12/10/2026 11:00 +01:00")]        // not ISO 8601 (case 17)
    [InlineData("2026-12-10T10:00:00.12345678Z")]  // eight digits after the point (case 47)
    [InlineData("2026-12-10T10:00:00+0100")]       // offset without a colon
    [InlineData("2026-12-10T10:00:00.Z")]          // a point with no digits after it
    [InlineData("2026-12-10T10:00Z")]              // no seconds
    [InlineData("2026-12-10 10:00:00Z")]           // a space instead of T
    [InlineData("2026-02-30T10:00:00Z")]           // no such day
    [InlineData("2026-12-10T10:00:00+15:00")]      // an offset beyond ±14:00
    [InlineData("2026-12-10T10:00:00Z\n")]         // a trailing newline
    [InlineData("   ")]                            // spaces only
    public async Task CreateBooking_StartNotIsoWithOffset_Returns400OnStart(string start)
    {
        var response = await PostBookingAsync(new { roomId = 1, start, end = At("11:00"), bookedBy = "Anna" });

        await AssertErrorsOnAsync(response, "start");
    }

    // Case 18, plus an end without an offset.
    [Theory]
    [Trait("Spec", "BOOK-03")]
    [InlineData(null)]                  // missing (case 18)
    [InlineData("2026-12-10T11:00:00")] // no offset
    public async Task CreateBooking_EndMissingOrNoOffset_Returns400OnEnd(string? end)
    {
        var response = await PostBookingAsync(new { roomId = 1, start = At("10:00"), end, bookedBy = "Anna" });

        await AssertErrorsOnAsync(response, "end");
    }

    // Case 19.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_StartsAMinuteAgo_Returns400OnStart()
    {
        var response = await BookAsync("07:59", "08:30");

        await AssertErrorsOnAsync(response, "start");
    }

    // Case 21: missing, or nothing left after trimming.
    [Theory]
    [Trait("Spec", "BOOK-05")]
    [InlineData(null)] // missing
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task CreateBooking_NoBookedBy_Returns400OnBookedBy(string? bookedBy)
    {
        var response = await PostBookingAsync(new { roomId = 1, start = At("10:00"), end = At("11:00"), bookedBy });

        await AssertErrorsOnAsync(response, "bookedBy");
    }

    // Case 22.
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public async Task CreateBooking_BookedByIs101Characters_Returns400OnBookedBy()
    {
        var response = await BookAsync("10:00", "11:00", bookedBy: new string('a', 101));

        await AssertErrorsOnAsync(response, "bookedBy");
    }

    // Case 26: bad input is reported before the unknown room, and every error at once.
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public async Task CreateBooking_InvalidInputForUnknownRoom_Returns400WithEveryError()
    {
        var response = await BookAsync("11:00", "10:00", roomId: 99, bookedBy: "");

        var errors = await AssertErrorsOnAsync(response, "end", "bookedBy");
        Assert.Equal("End must be after start.", errors.GetProperty("end")[0].GetString());
        Assert.Equal("BookedBy is required.", errors.GetProperty("bookedBy")[0].GetString());
    }

    // Case 27: bad input is reported before the conflict with A.
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public async Task CreateBooking_InvalidInputOverlappingA_Returns400()
    {
        await GivenBookingAAsync();

        var response = await BookAsync("09:30", "10:30", bookedBy: "");

        await AssertErrorsOnAsync(response, "bookedBy");
    }

    // Case 28: a start that can't be read adds no "end after start" or "in the past" errors.
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public async Task CreateBooking_UnreadableStart_Returns400OnlyOnStartAndBookedBy()
    {
        var response = await PostBookingAsync(new { roomId = 1, start = "tomorrow", end = At("10:00"), bookedBy = "" });

        await AssertErrorsOnAsync(response, "start", "bookedBy");
    }

    // Case 29, plus a number sent as a string, which is also the wrong JSON type.
    [Theory]
    [Trait("Spec", "BOOK-15")]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("""{ "roomId": "one", "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""")]
    [InlineData("""{ "roomId": "1", "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""")]
    public async Task CreateBooking_BodyUnreadable_Returns400WithoutErrors(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.False((await ReadJsonAsync(response)).TryGetProperty("errors", out _));
    }

    // Case 48.
    [Fact]
    [Trait("Spec", "BOOK-15")]
    public async Task CreateBooking_ContentTypeNotJson_Returns415()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""";
        using var content = new StringContent(body, Encoding.UTF8, "text/plain");

        var response = await Client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
