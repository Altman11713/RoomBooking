using System.Net;
using System.Net.Http.Json;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Api;

/// <summary>The acceptance cases where a booking is created (201), or its room doesn't exist (404).</summary>
public class CreateBookingTests : ApiTest
{
    // Case 1: right after A, sending an id and a createdAt, which are ignored.
    [Fact]
    [Trait("Spec", "BOOK-08")]
    [Trait("Spec", "BOOK-12")]
    [Trait("Spec", "BOOK-15")]
    public async Task CreateBooking_StartsWhenAEnds_Returns201AndIgnoresIdAndCreatedAt()
    {
        await GivenBookingAAsync();
        var sentId = Guid.NewGuid();

        var response = await PostBookingAsync(new
        {
            id = sentId,
            roomId = 1,
            start = At("10:00"),
            end = At("11:00"),
            bookedBy = "Bob",
            createdAt = At("06:00"),
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await ReadJsonAsync(response);
        var id = booking.GetProperty("id").GetGuid();
        Assert.NotEqual(sentId, id);
        Assert.Equal($"/bookings/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(1, booking.GetProperty("roomId").GetInt32());
        Assert.Equal("2026-12-10T10:00:00Z", booking.GetProperty("start").GetString());
        Assert.Equal("2026-12-10T11:00:00Z", booking.GetProperty("end").GetString());
        Assert.Equal("Bob", booking.GetProperty("bookedBy").GetString());
        Assert.Equal("2026-12-10T08:00:00Z", booking.GetProperty("createdAt").GetString());
    }

    // Case 2: right before A, starting exactly now.
    [Fact]
    [Trait("Spec", "BOOK-08")]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_EndsWhenAStarts_Returns201()
    {
        await GivenBookingAAsync();

        var response = await BookAsync("08:00", "09:00");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Case 8: the same time as A, in another room.
    [Fact]
    [Trait("Spec", "BOOK-09")]
    public async Task CreateBooking_SameTimeInOtherRoom_Returns201()
    {
        await GivenBookingAAsync();

        var response = await BookAsync("09:00", "10:00", roomId: 2);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Case 10: times sent with an offset come back in UTC, with a Z.
    [Theory]
    [Trait("Spec", "BOOK-10")]
    [InlineData("2026-12-10T10:00:00+01:00", "2026-12-10T11:00:00+01:00", "2026-12-10T09:00:00Z", "2026-12-10T10:00:00Z")] // case 10
    [InlineData("2026-12-10T05:00:00-05:00", "2026-12-10T06:00:00-05:00", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z")] // a negative offset
    public async Task CreateBooking_TimesWithOffset_ReturnsThemInUtc(string start, string end, string utcStart, string utcEnd)
    {
        var response = await PostBookingAsync(new { roomId = 1, start, end, bookedBy = "Anna" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await ReadJsonAsync(response);
        Assert.Equal(utcStart, booking.GetProperty("start").GetString());
        Assert.Equal(utcEnd, booking.GetProperty("end").GetString());
    }

    // Case 11: a fraction of a second is kept, also after a round trip through the database.
    [Theory]
    [Trait("Spec", "BOOK-10")]
    [InlineData("2026-12-10T10:00:00.5Z")]       // case 11
    [InlineData("2026-12-10T10:00:00.1234567Z")] // all seven digits
    public async Task CreateBooking_StartWithFraction_KeepsTheFraction(string start)
    {
        var response = await PostBookingAsync(new { roomId = 1, start, end = At("11:00"), bookedBy = "Anna" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(start, (await ReadJsonAsync(response)).GetProperty("start").GetString());
        var readBack = await Client.GetAsync(response.Headers.Location);
        Assert.Equal(start, (await ReadJsonAsync(readBack)).GetProperty("start").GetString());
    }

    // Case 20: starting exactly now is allowed.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_StartsNow_Returns201()
    {
        var response = await BookAsync("08:00", "08:30");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Case 23: a name of exactly 100 characters, also with spaces around it, which are trimmed first.
    [Theory]
    [Trait("Spec", "BOOK-05")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateBooking_BookedByIs100Characters_Returns201(string spaces)
    {
        var response = await BookAsync("10:00", "11:00", bookedBy: spaces + new string('a', 100) + spaces);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Case 24: the name is trimmed, both in the 201 and when it's read back.
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public async Task CreateBooking_BookedByWithSpaces_StoresItTrimmed()
    {
        var response = await BookAsync("10:00", "11:00", bookedBy: "  Florin ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Florin", (await response.Content.ReadFromJsonAsync<BookingResponse>())?.BookedBy);
        var stored = await Client.GetFromJsonAsync<BookingResponse>(response.Headers.Location);
        Assert.Equal("Florin", stored?.BookedBy);
    }

    // Case 25.
    [Fact]
    [Trait("Spec", "BOOK-06")]
    public async Task CreateBooking_RoomDoesNotExist_Returns404()
    {
        var response = await BookAsync("10:00", "11:00", roomId: 99);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Room not found", "Room 99 does not exist.");
    }
}
