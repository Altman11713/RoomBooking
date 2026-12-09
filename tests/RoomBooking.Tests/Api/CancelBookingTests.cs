using System.Net;

namespace RoomBooking.Tests.Api;

/// <summary>
/// Cancelling a booking. Each test makes its own <see cref="ApiFactory"/>, because the
/// tests delete booking A or move the clock.
/// </summary>
public class CancelBookingTests
{
    // Acceptance case 40.
    [Fact]
    [Trait("Spec", "CANCEL-01")]
    public async Task CancelBooking_ExistingBooking_Returns204AndBookingIsGone()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingA = await client.CreateBookingAsync("09:00", "10:00");

        var response = await client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        var lookup = await client.GetAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    // Acceptance case 41.
    [Fact]
    [Trait("Spec", "CANCEL-01")]
    public async Task CancelBooking_BookingInThePast_Returns204()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingA = await client.CreateBookingAsync("09:00", "10:00");
        factory.Time.SetUtcNow(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var response = await client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
