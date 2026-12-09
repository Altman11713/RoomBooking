using System.Globalization;
using System.Text.Json;

using RoomBooking.Api.Common;

namespace RoomBooking.Tests.Unit;

public class UtcDateTimeOffsetJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new UtcDateTimeOffsetJsonConverter() } };

    [Theory]
    [Trait("Spec", "BOOK-10")]
    [InlineData("2026-12-10T10:00:00+01:00", "\"2026-12-10T09:00:00Z\"")]          // offset becomes UTC (case 10)
    [InlineData("2026-12-10T09:00:00Z", "\"2026-12-10T09:00:00Z\"")]               // already UTC
    [InlineData("2026-12-10T10:00:00.5Z", "\"2026-12-10T10:00:00.5Z\"")]           // fraction kept (case 11)
    [InlineData("2026-12-10T10:00:00.1234567Z", "\"2026-12-10T10:00:00.1234567Z\"")] // all seven digits kept
    [InlineData("2026-12-10T10:00:00.50Z", "\"2026-12-10T10:00:00.5Z\"")]          // trailing zero dropped
    [InlineData("2026-12-10T10:00:00.000Z", "\"2026-12-10T10:00:00Z\"")]           // zero fraction: no point
    public void Write_AnyOffset_WritesUtcWithZ(string time, string expectedJson)
    {
        var value = DateTimeOffset.Parse(time, CultureInfo.InvariantCulture);

        var json = JsonSerializer.Serialize(value, Options);

        Assert.Equal(expectedJson, json);
    }

    // Request times are read as strings and checked by the validator (D-014). Reading a
    // DateTimeOffset here would accept a time without an offset, which BOOK-03 forbids.
    [Fact]
    [Trait("Spec", "BOOK-03")]
    public void Read_AnyTime_Throws()
    {
        const string json = "\"2026-12-10T10:00:00\"";

        Action read = () => JsonSerializer.Deserialize<DateTimeOffset>(json, Options);

        Assert.Throws<NotSupportedException>(read);
    }
}
