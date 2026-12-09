using System.Net;
using System.Net.Http.Json;

using RoomBooking.Api.Rooms;

namespace RoomBooking.Tests.Api;

public class RoomTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Acceptance case 46, with the full body from the API contract.
    [Fact]
    [Trait("Spec", "ROOM-01")]
    public async Task ListRooms_SeededRooms_Returns200SortedByName()
    {
        var response = await _client.GetAsync(new Uri("/rooms", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        RoomResponse[] expected =
        [
            new(3, "Aalborg", 12),
            new(1, "Aarhus", 8),
            new(4, "Esbjerg", 2),
            new(2, "Odense", 4),
        ];
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<RoomResponse[]>());
    }
}
