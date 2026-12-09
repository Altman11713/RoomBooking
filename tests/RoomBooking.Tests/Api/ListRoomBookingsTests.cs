using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Api;

/// <summary>
/// Listing a room's bookings. Each test makes its own <see cref="ApiFactory"/>, because
/// the Givens differ: the order bookings were made in, and the time on the clock.
/// </summary>
public class ListRoomBookingsTests
{
    // Acceptance case 35.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_CreatedOutOfOrder_ReturnsSortedByStart()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingB = await CreateBookingAsync(client, "10:00", "11:00", "Bob");
        var bookingA = await CreateBookingAsync(client, "09:00", "10:00", "Anna");

        var response = await client.GetAsync(new Uri("/rooms/1/bookings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bookings = await response.Content.ReadFromJsonAsync<BookingResponse[]>();
        Assert.NotNull(bookings);
        Assert.Equal([bookingA, bookingB], bookings);
    }

    // Acceptance case 36.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_BookingInThePast_StillListed()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingA = await CreateBookingAsync(client, "09:00", "10:00", "Anna");
        factory.Time.SetUtcNow(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var response = await client.GetAsync(new Uri("/rooms/1/bookings", UriKind.Relative));

        var bookings = await response.Content.ReadFromJsonAsync<BookingResponse[]>();
        Assert.NotNull(bookings);
        Assert.Equal([bookingA], bookings);
    }

    // Acceptance case 37.
    [Fact]
    [Trait("Spec", "LIST-01")]
    public async Task ListRoomBookings_RoomWithoutBookings_ReturnsEmptyList()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await CreateBookingAsync(client, "09:00", "10:00", "Anna");

        var response = await client.GetAsync(new Uri("/rooms/2/bookings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bookings = await response.Content.ReadFromJsonAsync<BookingResponse[]>();
        Assert.NotNull(bookings);
        Assert.Empty(bookings);
    }

    // Acceptance case 38, plus the ids just below and just above the seeded rooms (1 to 4).
    [Theory]
    [Trait("Spec", "LIST-02")]
    [InlineData(99)]
    [InlineData(0)]
    [InlineData(5)]
    public async Task ListRoomBookings_UnknownRoom_Returns404RoomNotFound(int roomId)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri($"/rooms/{roomId}/bookings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Room not found", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal($"Room {roomId} does not exist.", problem.RootElement.GetProperty("detail").GetString());
    }

    // Acceptance case 39. The route only matches a whole number, so "abc" never reaches
    // the endpoint.
    [Fact]
    [Trait("Spec", "LIST-02")]
    public async Task ListRoomBookings_RoomIdNotANumber_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/rooms/abc/bookings", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Books room 1 on 2026-12-10 (UTC) and returns the stored booking.
    private static async Task<BookingResponse> CreateBookingAsync(HttpClient client, string start, string end, string bookedBy)
    {
        var request = new { roomId = 1, start = $"2026-12-10T{start}:00Z", end = $"2026-12-10T{end}:00Z", bookedBy };
        var response = await client.PostAsJsonAsync(new Uri("/bookings", UriKind.Relative), request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookingResponse>()
            ?? throw new InvalidOperationException("The 201 response had no booking in its body.");
    }
}
