using System.Net;

namespace RoomBooking.Tests.Api;

/// <summary>The acceptance cases where a booking overlaps another one in the same room (409).</summary>
public class BookingConflictTests : ApiTest
{
    // Cases 3 to 7: each overlaps booking A, 09:00–10:00Z.
    [Theory]
    [Trait("Spec", "BOOK-07")]
    [InlineData("09:30", "10:30")] // overlaps the end of A (case 3)
    [InlineData("08:30", "09:30")] // overlaps the start of A (case 4)
    [InlineData("09:15", "09:45")] // inside A (case 5)
    [InlineData("08:30", "10:30")] // covers all of A (case 6)
    [InlineData("09:00", "10:00")] // exactly the same as A (case 7)
    public async Task CreateBooking_OverlapsA_Returns409AndStoresNothing(string start, string end)
    {
        await GivenBookingAAsync();

        var response = await BookAsync(start, end);

        var problem = await AssertProblemAsync(response, HttpStatusCode.Conflict, "Booking conflict");
        Assert.Equal("Room 1 is already booked for part of this time.", problem.GetProperty("detail").GetString());
        Assert.Equal(1, await CountBookingsAsync());
    }

    // Case 9: 10:30–11:00 at +01:00 is 09:30–10:00Z, inside A.
    [Fact]
    [Trait("Spec", "BOOK-10")]
    public async Task CreateBooking_OverlapWrittenWithOtherOffset_Returns409()
    {
        await GivenBookingAAsync();

        var response = await PostBookingAsync(new
        {
            roomId = 1,
            start = "2026-12-10T10:30:00+01:00",
            end = "2026-12-10T11:00:00+01:00",
            bookedBy = "Bob",
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // Case 30: twenty requests for the same slot, all sent at the same moment.
    [Fact]
    [Trait("Spec", "BOOK-11")]
    public async Task CreateBooking_TwentyRequestsForSameSlotAtOnce_ExactlyOneSucceeds()
    {
        var startSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = Enumerable.Range(0, 20).Select(_ => BookWhenSignalledAsync(startSignal.Task, "12:00", "13:00")).ToList();

        startSignal.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await CountBookingsAsync());
    }

    // Case 31: two different slots that overlap, sent at the same moment.
    [Fact]
    [Trait("Spec", "BOOK-11")]
    public async Task CreateBooking_TwoOverlappingSlotsAtOnce_ExactlyOneSucceeds()
    {
        var startSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new[]
        {
            BookWhenSignalledAsync(startSignal.Task, "12:00", "13:00"),
            BookWhenSignalledAsync(startSignal.Task, "12:30", "13:30"),
        };

        startSignal.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, await CountBookingsAsync());
    }

    // Waits for the start signal, so that every request is sent at the same moment.
    private async Task<HttpResponseMessage> BookWhenSignalledAsync(Task startSignal, string start, string end)
    {
        await startSignal;
        return await BookAsync(start, end);
    }
}
