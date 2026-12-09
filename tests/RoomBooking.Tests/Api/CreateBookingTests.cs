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
        var response = await PostBookingAsync(body);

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

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["roomId"], await ErrorFieldsAsync(response));
    }

    // Acceptance case 19, over HTTP. Together with the next test, this only holds if the
    // endpoint uses the injected clock (fixed at 08:00Z), whatever the real date is.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_StartBeforeNow_Returns400WithErrorOnStart()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T07:59:00Z", "end": "2026-12-10T08:30:00Z", "bookedBy": "Anna" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["start"], await ErrorFieldsAsync(response));
    }

    // Acceptance case 20, over HTTP. Only "not refused" for now: step 3 of the build
    // order makes this a 201.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_StartEqualsNow_IsNotRefused()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T08:00:00Z", "end": "2026-12-10T08:30:00Z", "bookedBy": "Anna" }""";

        var response = await PostBookingAsync(body);

        Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Acceptance case 26: input errors (step 1) win over an unknown room (step 2).
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public async Task CreateBooking_UnknownRoomAndInvalidInput_Returns400NotRoomNotFound()
    {
        const string body = """{ "roomId": 99, "start": "2026-12-10T11:00:00Z", "end": "2026-12-10T10:00:00Z", "bookedBy": "" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["bookedBy", "end"], (await ErrorFieldsAsync(response)).Order(StringComparer.Ordinal));
    }

    private async Task<HttpResponseMessage> PostBookingAsync(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);
    }

    // The names of the fields in a validation problem's "errors".
    private static async Task<List<string>> ErrorFieldsAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return [.. problem.RootElement.GetProperty("errors").EnumerateObject().Select(error => error.Name)];
    }
}
