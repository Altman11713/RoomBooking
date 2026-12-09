using System.Text.Json;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The OpenAPI document behind Swagger lists, for each endpoint, the responses the spec
/// gives it (D-026). Not a rule of the spec: it keeps Swagger honest about the API.
/// </summary>
public class OpenApiDocumentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/bookings", "post", "201,400,404,409")]
    [InlineData("/bookings/{id}", "get", "200,404")]
    [InlineData("/bookings/{id}", "delete", "204,404")]
    [InlineData("/rooms/{roomId}/bookings", "get", "200,404")]
    [InlineData("/rooms", "get", "200")]
    public async Task OpenApiDocument_Endpoint_ListsEveryResponseFromTheSpec(string path, string method, string expectedStatuses)
    {
        var response = await _client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var responses = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses");
        var statuses = responses.EnumerateObject().Select(status => status.Name).Order(StringComparer.Ordinal);
        Assert.Equal(expectedStatuses, string.Join(',', statuses));
        var success = responses.EnumerateObject().Single(status => status.Name.StartsWith('2'));
        Assert.Equal(success.Name != "204", success.Value.TryGetProperty("content", out _));
    }
}
