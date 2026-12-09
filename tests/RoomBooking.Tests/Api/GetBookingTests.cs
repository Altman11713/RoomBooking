using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Api;

public class GetBookingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance case 32.
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_ExistingBooking_Returns200WithBooking()
    {
        var bookingA = new { roomId = 1, start = "2026-12-10T09:00:00Z", end = "2026-12-10T10:00:00Z", bookedBy = "Anna" };
        var created = await _client.PostAsJsonAsync(new Uri("/bookings", UriKind.Relative), bookingA);
        var expected = await created.Content.ReadFromJsonAsync<BookingResponse>();

        var response = await _client.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<BookingResponse>());
    }

    // Acceptance case 33.
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_UnknownId_Returns404BookingNotFound()
    {
        var id = Guid.NewGuid();

        var response = await _client.GetAsync(new Uri($"/bookings/{id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Booking not found", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal($"Booking {id} does not exist.", problem.RootElement.GetProperty("detail").GetString());
    }

    // Acceptance case 34. The route only matches a Guid, so "abc" never reaches the
    // endpoint; the status code middleware still answers with problem details.
    [Fact]
    [Trait("Spec", "BOOK-14")]
    public async Task GetBooking_IdNotAGuid_Returns404()
    {
        var response = await _client.GetAsync(new Uri("/bookings/abc", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
