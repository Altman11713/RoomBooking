using System.Net;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using RoomBooking.Api.Data;

namespace RoomBooking.Tests.Api;

/// <summary>
/// Overlapping requests that arrive at the same moment (BOOK-11). Each test makes its
/// own <see cref="ApiFactory"/>: both cases start from no bookings and use times that
/// overlap each other.
/// </summary>
public class ConcurrentBookingTests
{
    // Acceptance case 30.
    [Fact]
    [Trait("Spec", "BOOK-11")]
    public async Task CreateBooking_TwentyRequestsForSameSlotAtOnce_ExactlyOneSucceeds()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var startSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = Enumerable.Range(0, 20)
            .Select(_ => PostWhenSignalledAsync(client, startSignal.Task, "12:00", "13:00"))
            .ToList();

        startSignal.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await CountBookingsAsync(factory));
    }

    // Acceptance case 31: two different slots that overlap.
    [Fact]
    [Trait("Spec", "BOOK-11")]
    public async Task CreateBooking_TwoOverlappingSlotsAtOnce_ExactlyOneSucceeds()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var startSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new[]
        {
            PostWhenSignalledAsync(client, startSignal.Task, "12:00", "13:00"),
            PostWhenSignalledAsync(client, startSignal.Task, "12:30", "13:30"),
        };

        startSignal.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, await CountBookingsAsync(factory));
    }

    // Waits for the start signal, so that every request is sent at the same moment.
    private static async Task<HttpResponseMessage> PostWhenSignalledAsync(
        HttpClient client, Task startSignal, string start, string end)
    {
        await startSignal;
        var body = $$"""{ "roomId": 1, "start": "2026-12-10T{{start}}:00Z", "end": "2026-12-10T{{end}}:00Z", "bookedBy": "Anna" }""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await client.PostAsync(new Uri("/bookings", UriKind.Relative), content);
    }

    private static async Task<int> CountBookingsAsync(ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Bookings.CountAsync();
    }
}
