using System.Net;
using System.Text;
using System.Text.Json;

namespace RoomBooking.Tests.Api;

/// <summary>
/// How times come back over HTTP (BOOK-10). These tests read the raw JSON text,
/// because deserializing would hide the difference between "Z" and "+00:00".
/// Their Given is "None", so they get their own database.
/// </summary>
public class BookingTimeFormatTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance case 10, plus createdAt.
    [Fact]
    [Trait("Spec", "BOOK-10")]
    public async Task CreateBooking_TimesWithOffset_ReturnsTimesInUtcWithZ()
    {
        var response = await PostBookingAsync("2026-12-10T10:00:00+01:00", "2026-12-10T11:00:00+01:00");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var booking = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("2026-12-10T09:00:00Z", booking.RootElement.GetProperty("start").GetString());
        Assert.Equal("2026-12-10T10:00:00Z", booking.RootElement.GetProperty("end").GetString());
        Assert.Equal("2026-12-10T08:00:00Z", booking.RootElement.GetProperty("createdAt").GetString());
    }

    // Acceptance case 11.
    [Fact]
    [Trait("Spec", "BOOK-10")]
    public async Task CreateBooking_StartWithFraction_ReturnsFractionKept()
    {
        var response = await PostBookingAsync("2026-12-10T10:00:00.5Z", "2026-12-10T11:00:00Z");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var booking = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("2026-12-10T10:00:00.5Z", booking.RootElement.GetProperty("start").GetString());
    }

    // The same output after a round trip through the database: GET reads the booking back
    // from SQLite, unlike the 201 above, which is built from the booking in memory.
    [Fact]
    [Trait("Spec", "BOOK-10")]
    public async Task GetBooking_StoredWithFraction_ReturnsUtcWithZAndFractionKept()
    {
        var created = await PostBookingAsync("2026-12-10T13:00:00.25+01:00", "2026-12-10T14:00:00+01:00");

        var response = await _client.GetAsync(created.Headers.Location);

        using var booking = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("2026-12-10T12:00:00.25Z", booking.RootElement.GetProperty("start").GetString());
        Assert.Equal("2026-12-10T13:00:00Z", booking.RootElement.GetProperty("end").GetString());
        Assert.Equal("2026-12-10T08:00:00Z", booking.RootElement.GetProperty("createdAt").GetString());
    }

    private async Task<HttpResponseMessage> PostBookingAsync(string start, string end)
    {
        var body = $$"""{ "roomId": 1, "start": "{{start}}", "end": "{{end}}", "bookedBy": "Anna" }""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);
    }
}
