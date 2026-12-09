using System.Net;
using System.Text;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using RoomBooking.Api.Data;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The acceptance cases whose Given is booking A. A is stored once for this class.
/// Cases that succeed add bookings chosen so that no other case here depends on them.
/// </summary>
public class BookingConflictTests(ApiFactoryWithBookingA factory) : IClassFixture<ApiFactoryWithBookingA>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance cases 3 to 7.
    [Theory]
    [Trait("Spec", "BOOK-07")]
    [InlineData("09:30", "10:30")] // overlaps the end of A
    [InlineData("08:30", "09:30")] // overlaps the start of A
    [InlineData("09:15", "09:45")] // inside A
    [InlineData("08:30", "10:30")] // covers all of A
    [InlineData("09:00", "10:00")] // exactly the same as A
    public async Task CreateBooking_OverlapsExistingBooking_Returns409AndStoresNothing(string start, string end)
    {
        var bookingsBefore = await CountBookingsAsync();

        var response = await PostBookingAsync(1, $"2026-12-10T{start}:00Z", $"2026-12-10T{end}:00Z");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Booking conflict", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("Room 1 is already booked for part of this time.", problem.RootElement.GetProperty("detail").GetString());
        Assert.Equal(bookingsBefore, await CountBookingsAsync());
    }

    private async Task<HttpResponseMessage> PostBookingAsync(int roomId, string start, string end, string bookedBy = "Bob")
    {
        var body = $$"""{ "roomId": {{roomId}}, "start": "{{start}}", "end": "{{end}}", "bookedBy": "{{bookedBy}}" }""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);
    }

    private async Task<int> CountBookingsAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Bookings.CountAsync();
    }
}
