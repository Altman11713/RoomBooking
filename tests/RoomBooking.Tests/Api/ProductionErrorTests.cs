using System.Net;
using System.Text;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using RoomBooking.Api.Data;

namespace RoomBooking.Tests.Api;

/// <summary>
/// Errors as a client sees them in Production, where there's no developer exception
/// page to fall back on.
/// </summary>
public class ProductionErrorTests
{
    // Acceptance case 29, in Production (see the comment in Program.cs).
    [Theory]
    [Trait("Spec", "BOOK-15")]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("""{ "roomId": "one", "start": "2026-12-10T10:00:00Z", "end": "2026-12-10T11:00:00Z", "bookedBy": "Anna" }""")]
    public async Task CreateBooking_BodyUnreadableInProduction_Returns400ProblemDetails(string body)
    {
        using var factory = new ProductionApiFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(new Uri("/bookings", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // CLAUDE.md: errors are problem details, including ones nobody planned for.
    [Fact]
    public async Task GetBooking_DatabaseFailsInProduction_Returns500ProblemDetails()
    {
        using var factory = new ProductionApiFactory();
        using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>()
                .Database.ExecuteSqlRawAsync("DROP TABLE Bookings");
        }

        var response = await client.GetAsync(new Uri($"/bookings/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(500, problem.RootElement.GetProperty("status").GetInt32());
    }
}
