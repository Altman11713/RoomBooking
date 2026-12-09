using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The acceptance cases whose Given is booking A and that must succeed. They live apart
/// from <see cref="BookingConflictTests"/>, so the bookings they add can never be what
/// makes a conflict case there get its 409. None of these overlap each other.
/// </summary>
public class BookingsNextToATests(ApiFactoryWithBookingA factory) : IClassFixture<ApiFactoryWithBookingA>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance cases 1 and 2.
    [Theory]
    [Trait("Spec", "BOOK-08")]
    [InlineData("10:00", "11:00")] // starts exactly when A ends
    [InlineData("08:00", "09:00")] // ends exactly when A starts
    public async Task CreateBooking_BackToBackWithExistingBooking_Returns201(string start, string end)
    {
        var response = await PostBookingAsync(1, start, end);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Acceptance case 8: the same time as A, in another room.
    [Fact]
    [Trait("Spec", "BOOK-09")]
    public async Task CreateBooking_SameTimeInOtherRoom_Returns201()
    {
        var response = await PostBookingAsync(2, "09:00", "10:00");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostBookingAsync(int roomId, string start, string end) =>
        _client.PostAsJsonAsync(
            new Uri("/bookings", UriKind.Relative),
            new { roomId, start = $"2026-12-10T{start}:00Z", end = $"2026-12-10T{end}:00Z", bookedBy = "Bob" });
}
