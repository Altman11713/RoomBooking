using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Data;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The base class for tests over HTTP. xUnit creates a new instance for every test, so
/// every test gets its own app, an empty database and a clock at 2026-12-10T08:00:00Z,
/// the "now" of the spec's acceptance cases (D-028).
/// </summary>
public abstract class ApiTest : IDisposable
{
    private readonly ApiFactory _app = new();

    protected ApiTest() => Client = _app.CreateClient();

    protected HttpClient Client { get; }

    protected FakeTimeProvider Clock => _app.Clock;

    /// <summary>A time on the day of the acceptance cases, in UTC: "09:00" becomes 2026-12-10T09:00:00Z.</summary>
    protected static string At(string time) => $"2026-12-10T{time}:00Z";

    /// <summary>
    /// Sends any body to <c>POST /bookings</c> as JSON. Properties set to null are left
    /// out, so null in a test means "missing from the body".
    /// </summary>
    protected Task<HttpResponseMessage> PostBookingAsync(object body) =>
        Client.PostAsJsonAsync(new Uri("/bookings", UriKind.Relative), body, LeaveOutNulls);

    private static readonly JsonSerializerOptions LeaveOutNulls =
        new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>Asks for a booking; times as in <see cref="At"/>.</summary>
    protected Task<HttpResponseMessage> BookAsync(string start, string end, int roomId = 1, string bookedBy = "Anna") =>
        PostBookingAsync(new { roomId, start = At(start), end = At(end), bookedBy });

    /// <summary>Stores a booking and returns it, for the "Given" of a case.</summary>
    protected async Task<BookingResponse> GivenBookingAsync(string start, string end, string bookedBy = "Anna")
    {
        var response = await BookAsync(start, end, bookedBy: bookedBy);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<BookingResponse>()
            ?? throw new InvalidOperationException("The 201 response had no booking in its body.");
    }

    /// <summary>Booking A of the spec: room 1, 09:00–10:00Z, booked by Anna.</summary>
    protected Task<BookingResponse> GivenBookingAAsync() => GivenBookingAsync("09:00", "10:00");

    protected static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Checks for a 400 with errors on exactly these fields, and returns the errors.</summary>
    protected static async Task<JsonElement> AssertErrorsOnAsync(HttpResponseMessage response, params string[] fields)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.Equal(fields.Order(), errors.EnumerateObject().Select(error => error.Name).Order());
        return errors;
    }

    /// <summary>
    /// Checks for a problem details response with this status, title and detail. A null
    /// detail means the response must have none, like the plain 404 (D-024).
    /// </summary>
    protected static async Task AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode status, string title, string? detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadJsonAsync(response);
        Assert.Equal(title, problem.GetProperty("title").GetString());
        Assert.Equal(detail, problem.TryGetProperty("detail", out var sent) ? sent.GetString() : null);
    }

    protected async Task<int> CountBookingsAsync()
    {
        using var scope = _app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Bookings.CountAsync();
    }

    public void Dispose()
    {
        Client.Dispose();
        _app.Dispose();
        GC.SuppressFinalize(this);
    }

    // Starts the API in memory, with its own SQLite file and a fixed clock.
    private sealed class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath =
            Path.Combine(Path.GetTempPath(), $"roombooking-tests-{Guid.NewGuid():N}.db");

        public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:RoomBooking", $"Data Source={_databasePath}");
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                // SQLite keeps pooled connections open, which would lock the file on Windows.
                SqliteConnection.ClearAllPools();
                File.Delete(_databasePath);
            }
        }
    }
}
