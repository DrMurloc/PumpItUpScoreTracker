using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Infrastructure;

internal static class PartOnRecord
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, IncludeFields = true, IgnoreReadOnlyProperties = true,
        RespectNullableAnnotations = true
    };

    public static byte[] Write(TheirPart part)
    {
        using var written = new MemoryStream();
        using (var packed = new BrotliStream(written, CompressionLevel.Optimal)) JsonSerializer.Serialize(packed, part, Options);
        return written.ToArray();
    }

    public static TheirPart? ReadWhereItStillCan(byte[] written)
    {
        try
        {
            using var packed = new BrotliStream(new MemoryStream(written), CompressionMode.Decompress);
            return JsonSerializer.Deserialize<TheirPart>(packed, Options);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException)
        {
            return null;
        }
    }
}
