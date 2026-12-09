using System.Net;
using System.Text.Json;

namespace RoomBooking.Tests.Api;

/// <summary>Shared checks on problem details responses.</summary>
public static class ProblemAssert
{
    /// <summary>
    /// The framework's plain 404 for an id of the wrong kind, which matches no endpoint:
    /// problem details titled "Not Found", with no detail (D-024).
    /// </summary>
    public static async Task PlainNotFoundAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Not Found", problem.RootElement.GetProperty("title").GetString());
        Assert.False(problem.RootElement.TryGetProperty("detail", out _));
    }
}
