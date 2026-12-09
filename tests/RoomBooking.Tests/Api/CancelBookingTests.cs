using System.Net;

namespace RoomBooking.Tests.Api;

/// <summary>The acceptance cases for cancelling a booking.</summary>
public class CancelBookingTests : ApiTest
{
    // Case 40.
    [Fact]
    [Trait("Spec", "CANCEL-01")]
    public async Task CancelBooking_Exists_Returns204AndDeletesIt()
    {
        var bookingA = await GivenBookingAAsync();

        var response = await Client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        var readAfter = await Client.GetAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, readAfter.StatusCode);
    }

    // Case 41: past bookings can be cancelled.
    [Fact]
    [Trait("Spec", "CANCEL-01")]
    public async Task CancelBooking_InThePast_Returns204()
    {
        var bookingA = await GivenBookingAAsync();
        Clock.SetUtcNow(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var response = await Client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // Case 42.
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_AlreadyCancelled_Returns404()
    {
        var bookingA = await GivenBookingAAsync();
        await Client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        var response = await Client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Booking not found", $"Booking {bookingA.Id} does not exist.");
    }

    // Case 43.
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_DoesNotExist_Returns404()
    {
        var id = Guid.NewGuid();

        var response = await Client.DeleteAsync(new Uri($"/bookings/{id}", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Booking not found", $"Booking {id} does not exist.");
    }

    // Case 44: an id that isn't a Guid matches no route, so it gets the plain 404 (D-024).
    [Fact]
    [Trait("Spec", "CANCEL-02")]
    public async Task CancelBooking_IdNotAGuid_Returns404()
    {
        var response = await Client.DeleteAsync(new Uri("/bookings/abc", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not Found", detail: null);
    }

    // Case 45: a cancelled booking no longer blocks its time.
    [Fact]
    [Trait("Spec", "CANCEL-03")]
    public async Task CreateBooking_SameTimeAsCancelledBooking_Returns201()
    {
        var bookingA = await GivenBookingAAsync();
        await Client.DeleteAsync(new Uri($"/bookings/{bookingA.Id}", UriKind.Relative));

        var response = await BookAsync("09:00", "10:00");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
