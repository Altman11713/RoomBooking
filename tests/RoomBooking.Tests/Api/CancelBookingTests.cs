using System.Net;
using System.Text.Json;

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

    // Acceptance case 42.
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_AlreadyCancelled_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingA = await client.CreateBookingAsync("09:00", "10:00");
        await client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        var response = await client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Acceptance case 43.
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_UnknownId_Returns404BookingNotFound()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        var response = await client.DeleteAsync(new Uri($"/bookings/{id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Booking not found", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal($"Booking {id} does not exist.", problem.RootElement.GetProperty("detail").GetString());
    }

    // Acceptance case 45.
    [Fact]
    [Trait("Spec", "CANCEL-03")]
    public async Task CreateBooking_SameSlotAsCancelledBooking_Returns201()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var bookingA = await client.CreateBookingAsync("09:00", "10:00");
        await client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        var rebooked = await client.CreateBookingAsync("09:00", "10:00", bookedBy: "Bob");

        Assert.Equal("Bob", rebooked.BookedBy);
    }

    // Acceptance case 44. The route only matches a Guid, so "abc" never reaches the endpoint.
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_IdNotAGuid_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync(new Uri("/bookings/abc", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
