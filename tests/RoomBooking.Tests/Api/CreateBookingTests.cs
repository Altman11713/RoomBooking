using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Data;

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

    // Acceptance case 48: a valid booking, but not sent as JSON.
    [Fact]
    [Trait("Spec", "BOOK-15")]
    public async Task CreateBooking_ContentTypeNotJson_Returns415()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T16:00:00Z", "end": "2026-12-10T17:00:00Z", "bookedBy": "Anna" }""";
        using var content = new StringContent(body, Encoding.UTF8, "text/plain");

        var response = await _client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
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

    // Acceptance case 20, over HTTP.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public async Task CreateBooking_StartEqualsNow_Returns201()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T08:00:00Z", "end": "2026-12-10T08:30:00Z", "bookedBy": "Anna" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // The API contract's example, plus the sent id and createdAt of acceptance case 1.
    [Fact]
    [Trait("Spec", "BOOK-12")]
    [Trait("Spec", "BOOK-15")]
    public async Task CreateBooking_ValidRequest_Returns201WithLocationAndBooking()
    {
        const string body = """
            {
              "roomId": 1,
              "start": "2026-12-10T10:00:00+01:00",
              "end": "2026-12-10T11:00:00+01:00",
              "bookedBy": "Florin",
              "id": "11111111-1111-1111-1111-111111111111",
              "createdAt": "2020-01-01T00:00:00Z"
            }
            """;

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        Assert.NotEqual(Guid.Parse("11111111-1111-1111-1111-111111111111"), booking.Id);
        Assert.Equal($"/bookings/{booking.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(1, booking.RoomId);
        Assert.Equal(At("09:00"), booking.Start);
        Assert.Equal(At("10:00"), booking.End);
        Assert.Equal("Florin", booking.BookedBy);
        Assert.Equal(At("08:00"), booking.CreatedAt);
    }

    // Acceptance case 23, over HTTP.
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public async Task CreateBooking_BookedByExactly100Characters_Returns201()
    {
        var body = $$"""{ "roomId": 1, "start": "2026-12-10T12:00:00Z", "end": "2026-12-10T13:00:00Z", "bookedBy": "{{new string('a', 100)}}" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Acceptance case 24: the trimmed name is what is stored and returned.
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public async Task CreateBooking_BookedByWithSurroundingSpaces_StoresAndReturnsTrimmedName()
    {
        const string body = """{ "roomId": 1, "start": "2026-12-10T13:00:00Z", "end": "2026-12-10T14:00:00Z", "bookedBy": "  Florin " }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        Assert.Equal("Florin", booking.BookedBy);
        using var scope = factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Bookings.SingleAsync(b => b.Id == booking.Id);
        Assert.Equal("Florin", stored.BookedBy);
    }

    // Acceptance case 25, plus the ids just below and just above the seeded rooms (1 to 4).
    [Theory]
    [Trait("Spec", "BOOK-06")]
    [InlineData(99)]
    [InlineData(0)]
    [InlineData(5)]
    public async Task CreateBooking_UnknownRoom_Returns404RoomNotFound(int roomId)
    {
        var body = $$"""{ "roomId": {{roomId}}, "start": "2026-12-10T15:00:00Z", "end": "2026-12-10T16:00:00Z", "bookedBy": "Anna" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Room not found", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal($"Room {roomId} does not exist.", problem.RootElement.GetProperty("detail").GetString());
    }

    // Every seeded room can be booked. Room 1 is covered by the tests above.
    [Theory]
    [Trait("Spec", "BOOK-06")]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task CreateBooking_SeededRoom_Returns201(int roomId)
    {
        var body = $$"""{ "roomId": {{roomId}}, "start": "2026-12-10T15:00:00Z", "end": "2026-12-10T16:00:00Z", "bookedBy": "Anna" }""";

        var response = await PostBookingAsync(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // A moment on 2026-12-10 in UTC, from a time like "09:30".
    private static DateTimeOffset At(string time) =>
        DateTimeOffset.Parse($"2026-12-10T{time}:00Z", CultureInfo.InvariantCulture);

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
