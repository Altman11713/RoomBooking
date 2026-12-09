using RoomBooking.Api.Bookings;

namespace RoomBooking.Tests.Unit;

public class CreateBookingValidatorTests
{
    [Fact]
    public void Validate_ValidRequest_ReturnsNoErrors()
    {
        var request = ValidRequest();

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance case 12.
    [Fact]
    [Trait("Spec", "BOOK-01")]
    public void Validate_RoomIdMissing_ReturnsErrorOnRoomId()
    {
        var request = ValidRequest() with { RoomId = null };

        var errors = Validate(request);

        Assert.Equal(["roomId"], errors.Keys);
    }

    // Acceptance cases 15, 16, 17 and 47, plus a missing start and other formats the spec rules out.
    [Theory]
    [Trait("Spec", "BOOK-03")]
    [InlineData(null)]                             // missing
    [InlineData("")]                               // empty
    [InlineData("2026-12-10T11:00:00")]            // no offset (case 15)
    [InlineData("tomorrow")]                       // not a time (case 16)
    [InlineData("12/10/2026 11:00 +01:00")]        // not ISO 8601 (case 17)
    [InlineData("2026-12-10T10:00:00.12345678Z")]  // eight digits after the point (case 47)
    [InlineData("2026-12-10T10:00Z")]              // no seconds
    [InlineData("2026-12-10 10:00:00Z")]           // space instead of T
    [InlineData("2026-12-10T10:00:00+0100")]       // offset without a colon
    [InlineData("2026-12-10T10:00:00.Z")]          // a point with no digits after it
    [InlineData("2026-02-30T10:00:00Z")]           // right shape, but no such day
    [InlineData("2026-12-10T10:00:00Z\n")]         // a trailing newline (both layers refuse it)
    [InlineData("2026-12-10T10:00:00+15:00")]      // right shape, but beyond the ±14:00 .NET can hold
    [InlineData("   ")]                            // spaces only
    public void Validate_StartMissingOrNotIsoWithOffset_ReturnsErrorOnStart(string? start)
    {
        var request = ValidRequest() with { Start = start };

        var errors = Validate(request);

        Assert.Equal(["start"], errors.Keys);
    }

    // Acceptance case 18, plus an end without an offset.
    [Theory]
    [Trait("Spec", "BOOK-03")]
    [InlineData(null)]                   // missing (case 18)
    [InlineData("2026-12-10T11:00:00")]  // no offset
    public void Validate_EndMissingOrNotIsoWithOffset_ReturnsErrorOnEnd(string? end)
    {
        var request = ValidRequest() with { End = end };

        var errors = Validate(request);

        Assert.Equal(["end"], errors.Keys);
    }

    // Every way the spec allows to write a start of 10:00Z.
    [Theory]
    [Trait("Spec", "BOOK-03")]
    [InlineData("2026-12-10T10:00:00Z")]          // UTC
    [InlineData("2026-12-10T11:00:00+01:00")]     // positive offset
    [InlineData("2026-12-10T05:00:00-05:00")]     // negative offset
    [InlineData("2026-12-10T10:00:00.5Z")]        // one digit after the point (case 11)
    [InlineData("2026-12-10T10:00:00.1234567Z")]  // seven digits, the most allowed
    public void Validate_StartIsoWithOffset_ReturnsNoErrors(string start)
    {
        var request = ValidRequest() with { Start = start };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance cases 13 and 14, plus the same moment written with two offsets.
    [Theory]
    [Trait("Spec", "BOOK-02")]
    [InlineData("2026-12-10T10:00:00Z", "2026-12-10T10:00:00Z")]       // start equals end (case 13)
    [InlineData("2026-12-10T11:00:00Z", "2026-12-10T10:00:00Z")]       // end before start (case 14)
    [InlineData("2026-12-10T11:00:00+01:00", "2026-12-10T10:00:00Z")]  // the same moment, different offsets
    public void Validate_StartNotBeforeEnd_ReturnsErrorOnEnd(string start, string end)
    {
        var request = ValidRequest() with { Start = start, End = end };

        var errors = Validate(request);

        Assert.Equal(["end"], errors.Keys);
    }

    [Fact]
    [Trait("Spec", "BOOK-02")]
    public void Validate_EndOneTickAfterStart_ReturnsNoErrors()
    {
        var request = ValidRequest() with { Start = "2026-12-10T10:00:00Z", End = "2026-12-10T10:00:00.0000001Z" };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance case 19, plus one tick before now, and a minute before now written with an offset.
    [Theory]
    [Trait("Spec", "BOOK-04")]
    [InlineData("2026-12-10T07:59:00Z")]           // a minute before now (case 19)
    [InlineData("2026-12-10T07:59:59.9999999Z")]   // one tick before now
    [InlineData("2026-12-10T08:59:00+01:00")]      // a minute before now, written with an offset
    public void Validate_StartBeforeNow_ReturnsErrorOnStart(string start)
    {
        var request = ValidRequest() with { Start = start };

        var errors = Validate(request);

        Assert.Equal(["start"], errors.Keys);
    }

    // Acceptance case 20.
    [Fact]
    [Trait("Spec", "BOOK-04")]
    public void Validate_StartEqualsNow_ReturnsNoErrors()
    {
        var request = ValidRequest() with { Start = "2026-12-10T08:00:00Z" };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance case 21, plus a non-breaking space, which string.Trim() removes too.
    [Theory]
    [Trait("Spec", "BOOK-05")]
    [InlineData(null)]       // missing
    [InlineData("")]         // empty
    [InlineData("   ")]      // spaces only
    [InlineData("\t\n")]     // tab and newline only
    [InlineData(" ")]   // a non-breaking space only
    public void Validate_BookedByMissingOrBlank_ReturnsErrorOnBookedBy(string? bookedBy)
    {
        var request = ValidRequest() with { BookedBy = bookedBy };

        var errors = Validate(request);

        Assert.Equal(["bookedBy"], errors.Keys);
    }

    // Acceptance case 22.
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public void Validate_BookedByLongerThan100Characters_ReturnsErrorOnBookedBy()
    {
        var request = ValidRequest() with { BookedBy = new string('a', 101) };

        var errors = Validate(request);

        Assert.Equal(["bookedBy"], errors.Keys);
    }

    // Acceptance case 23 (100 characters), plus the shortest name allowed.
    [Theory]
    [Trait("Spec", "BOOK-05")]
    [InlineData(1)]
    [InlineData(100)]
    public void Validate_BookedByLengthWithinLimits_ReturnsNoErrors(int length)
    {
        var request = ValidRequest() with { BookedBy = new string('a', length) };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Acceptance case 24, plus 100 characters with spaces around them:
    // the length is measured after trimming.
    [Theory]
    [Trait("Spec", "BOOK-05")]
    [InlineData("  Florin ")]
    [InlineData("  aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa  ")]
    public void Validate_BookedByWithSurroundingWhitespace_ReturnsNoErrors(string bookedBy)
    {
        var request = ValidRequest() with { BookedBy = bookedBy };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // Step 1 of BOOK-13: all field errors come back together, not just the first.
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public void Validate_EveryFieldInvalid_ReturnsAllErrorsTogether()
    {
        var request = new CreateBookingRequest(RoomId: null, Start: "tomorrow", End: "2026-12-10T11:00:00", BookedBy: "");

        var errors = Validate(request);

        Assert.Equal(["bookedBy", "end", "roomId", "start"], errors.Keys.Order(StringComparer.Ordinal));
    }

    // Acceptance case 28: a start that can't be read is not compared with end or now.
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public void Validate_StartUnreadable_SkipsTimeComparisons()
    {
        var request = ValidRequest() with { Start = "tomorrow", End = "2026-12-10T10:00:00Z", BookedBy = "" };

        var errors = Validate(request);

        Assert.Equal(["bookedBy", "start"], errors.Keys.Order(StringComparer.Ordinal));
        Assert.StartsWith("Start must be an ISO 8601 time", Assert.Single(errors["start"]), StringComparison.Ordinal);
    }

    // The mirror of case 28: an end that can't be read skips BOOK-02, but the start is
    // still checked against now (BOOK-04).
    [Fact]
    [Trait("Spec", "BOOK-13")]
    public void Validate_EndUnreadable_StillChecksStartAgainstNow()
    {
        var request = ValidRequest() with { Start = "2026-12-10T07:00:00Z", End = "tomorrow" };

        var errors = Validate(request);

        Assert.Equal(["end", "start"], errors.Keys.Order(StringComparer.Ordinal));
        Assert.StartsWith("End must be an ISO 8601 time", Assert.Single(errors["end"]), StringComparison.Ordinal);
        Assert.Equal("Start must not be in the past.", Assert.Single(errors["start"]));
    }

    // A valid request comes back as clean values: times parsed, name trimmed (case 24).
    [Fact]
    [Trait("Spec", "BOOK-05")]
    public void TryValidate_ValidRequest_ReturnsParsedTimesAndTrimmedName()
    {
        var request = ValidRequest() with { Start = "2026-12-10T11:00:00+01:00", BookedBy = "  Florin " };

        var isValid = CreateBookingValidator.TryValidate(request, Now, out var input, out _);

        Assert.True(isValid);
        Assert.Equal(new BookingInput(1, new TimeRange(Now.AddHours(2), Now.AddHours(3)), "Florin"), input);
    }

    // "Z" must mean UTC on every machine, never the server's own time zone.
    [Fact]
    [Trait("Spec", "BOOK-03")]
    public void TryValidate_StartWithZ_ReadsItAsUtc()
    {
        var request = ValidRequest() with { Start = "2026-12-10T10:00:00Z" };

        CreateBookingValidator.TryValidate(request, Now, out var input, out _);

        Assert.NotNull(input);
        Assert.Equal(TimeSpan.Zero, input.Time.Start.Offset);
        Assert.Equal(Now.AddHours(2), input.Time.Start);
    }

    // The "now" of the spec's acceptance cases.
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    // Most tests are about the errors, so this returns just those.
    private static Dictionary<string, string[]> Validate(CreateBookingRequest request)
    {
        CreateBookingValidator.TryValidate(request, Now, out _, out var errors);
        return errors;
    }

    // A request that passes every check. Each test changes only the field it is about.
    private static CreateBookingRequest ValidRequest() =>
        new(RoomId: 1, Start: "2026-12-10T10:00:00Z", End: "2026-12-10T11:00:00Z", BookedBy: "Anna");
}
