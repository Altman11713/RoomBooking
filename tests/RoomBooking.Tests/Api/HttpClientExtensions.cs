using System.Net.Http.Json;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Api;

/// <summary>Shared steps for the "Given" part of API tests.</summary>
public static class HttpClientExtensions
{
    /// <summary>Books a room on 2026-12-10 (UTC), for example "09:00" to "10:00", and returns the stored booking.</summary>
    public static async Task<BookingResponse> CreateBookingAsync(
        this HttpClient client, string start, string end, string bookedBy = "Anna", int roomId = 1)
    {
        var request = new { roomId, start = $"2026-12-10T{start}:00Z", end = $"2026-12-10T{end}:00Z", bookedBy };
        var response = await client.PostAsJsonAsync(new Uri("/bookings", UriKind.Relative), request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookingResponse>()
            ?? throw new InvalidOperationException("The 201 response had no booking in its body.");
    }
}
