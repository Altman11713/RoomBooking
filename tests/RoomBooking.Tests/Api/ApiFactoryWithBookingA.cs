using System.Net.Http.Json;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The API with the spec's booking A already stored: room 1, 09:00–10:00Z, booked by
/// Anna. A is created once per test class, before its first test runs.
/// </summary>
public class ApiFactoryWithBookingA : ApiFactory, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        using var client = CreateClient();
        var bookingA = new { roomId = 1, start = "2026-12-10T09:00:00Z", end = "2026-12-10T10:00:00Z", bookedBy = "Anna" };

        var response = await client.PostAsJsonAsync(new Uri("/bookings", UriKind.Relative), bookingA);

        response.EnsureSuccessStatusCode();
    }

    // Named in full because WebApplicationFactory has its own DisposeAsync. The database
    // file is deleted by ApiFactory.Dispose.
    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
