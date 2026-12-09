using System.Net;
using System.Text;
using System.Text.Json;

namespace RoomBooking.Tests.Api;

public class CreateBookingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance case 29, plus a number sent as a string, which is the wrong JSON type too.
    [Theory]
    [Trait("Spec", "BOOK-15")]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("""{ "roomId": "one", "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""")]
    [InlineData("""{ "roomId": "1", "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""")]
    public async Task CreateBooking_BodyUnreadable_Returns400WithoutFieldErrors(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, problem.RootElement.GetProperty("status").GetInt32());
        Assert.False(problem.RootElement.TryGetProperty("errors", out _));
    }

    // Acceptance case 12, over HTTP: checks that validation errors reach the client.
    [Fact]
    [Trait("Spec", "BOOK-01")]
    public async Task CreateBooking_RoomIdMissing_Returns400WithErrorOnRoomId()
    {
        const string body = """{ "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = problem.RootElement.GetProperty("errors");
        Assert.Equal(["roomId"], errors.EnumerateObject().Select(error => error.Name));
    }
}
