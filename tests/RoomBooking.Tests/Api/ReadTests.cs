using System.Net;
using System.Net.Http.Json;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Rooms;

namespace RoomBooking.Tests.Api;

/// <summary>The acceptance cases for reading: one booking, a room's bookings, and the rooms.</summary>
public class ReadTests : ApiTest
{
    // Case 32.
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_Exists_Returns200WithIt()
    {
        var bookingA = await GivenBookingAAsync();

        var response = await Client.GetAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(bookingA, await response.Content.ReadFromJsonAsync<BookingResponse>());
    }

    // Case 33.
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_DoesNotExist_Returns404()
    {
        var id = Guid.NewGuid();

        var response = await Client.GetAsync(new Uri($"/bookings/{id}", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Booking not found", $"Booking {id} does not exist.");
    }

    // Case 34: an id that isn't a Guid matches no route, so it gets the plain 404 (D-024).
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_IdNotAGuid_Returns404()
    {
        var response = await Client.GetAsync(new Uri("/bookings/abc", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not Found", detail: null);
    }

    // Case 35: B is created before A, but A starts first.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_CreatedOutOfOrder_ReturnsThemSortedByStart()
    {
        var bookingB = await GivenBookingAsync("10:00", "11:00", "Bob");
        var bookingA = await GivenBookingAAsync();

        var bookings = await Client.GetFromJsonAsync<List<BookingResponse>>(new Uri("/rooms/1/bookings", UriKind.Relative));

        Assert.Equal([bookingA, bookingB], bookings);
    }

    // Case 36: past bookings are still listed.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_BookingInThePast_ReturnsIt()
    {
        var bookingA = await GivenBookingAAsync();
        Clock.SetUtcNow(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var bookings = await Client.GetFromJsonAsync<List<BookingResponse>>(new Uri("/rooms/1/bookings", UriKind.Relative));

        Assert.Equal([bookingA], bookings);
    }

    // Case 37.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_RoomWithoutBookings_ReturnsEmptyList()
    {
        await GivenBookingAAsync();

        var bookings = await Client.GetFromJsonAsync<List<BookingResponse>>(new Uri("/rooms/2/bookings", UriKind.Relative));

        Assert.Equal([], bookings);
    }

    // Case 38.
    [Fact]
    [Trait("Spec", "LIST-02")]
    public async Task ListRoomBookings_RoomDoesNotExist_Returns404()
    {
        var response = await Client.GetAsync(new Uri("/rooms/99/bookings", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Room not found", "Room 99 does not exist.");
    }

    // Case 39: a room id that isn't a whole number matches no route, so it gets the plain 404 (D-024).
    [Fact]
    [Trait("Spec", "LIST-02")]
    public async Task ListRoomBookings_RoomIdNotANumber_Returns404()
    {
        var response = await Client.GetAsync(new Uri("/rooms/abc/bookings", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not Found", detail: null);
    }

    // Case 46: the spec's four rooms, sorted by exact character order.
    [Fact]
    [Trait("Spec", "ROOM-01")]
    public async Task ListRooms_Always_ReturnsRoomsSortedByName()
    {
        var rooms = await Client.GetFromJsonAsync<List<RoomResponse>>(new Uri("/rooms", UriKind.Relative));

        Assert.Equal(
            [new(3, "Aalborg", 12), new(1, "Aarhus", 8), new(4, "Esbjerg", 2), new RoomResponse(2, "Odense", 4)],
            rooms);
    }
}
