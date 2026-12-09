using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Unit;

public class CreateBookingValidatorTests
{
    [Fact]
    public void Validate_ValidRequest_ReturnsNoErrors()
    {
        var request = ValidRequest();

        var errors = CreateBookingValidator.Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance case 12.
    [Fact]
    [Trait("Spec", "BOOK-01")]
    public void Validate_RoomIdMissing_ReturnsErrorOnRoomId()
    {
        var request = ValidRequest() with { RoomId = null };

        var errors = CreateBookingValidator.Validate(request);

        Assert.Equal(["roomId"], errors.Keys);
    }

    // A request that passes every check. Each test changes only the field it is about.
    private static CreateBookingRequest ValidRequest() =>
        new(RoomId: 1, Start: "2026-12-10T10:00:00Z", End: "2026-12-10T11:00:00Z", BookedBy: "Anna");
}
