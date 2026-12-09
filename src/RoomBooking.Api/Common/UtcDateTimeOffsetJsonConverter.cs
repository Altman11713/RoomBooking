using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RoomBooking.Api.Common;

/// <summary>
/// Writes every <see cref="DateTimeOffset"/> in UTC with a <c>Z</c>, such as
/// <c>2026-12-10T09:00:00Z</c> (BOOK-10). System.Text.Json on its own would write
/// <c>+00:00</c>. Fractions of a second are kept, without trailing zeros. See D-021.
/// </summary>
public sealed class UtcDateTimeOffsetJsonConverter : JsonConverter<DateTimeOffset>
{
    // FFFFFFF writes up to seven digits and drops trailing zeros; with no fraction at
    // all, the point is dropped too.
    private const string UtcFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString(UtcFormat, CultureInfo.InvariantCulture));
}
