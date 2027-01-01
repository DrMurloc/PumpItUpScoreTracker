using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static class PatchJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Converters = { new JsonStringEnumConverter(), new Speed() }
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options)!;

    public static bool AreTheSame<T>(T one, T other) => Write(one) == Write(other);

    private sealed class Speed : JsonConverter<Bpm>
    {
        public override Bpm Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var speeds = JsonSerializer.Deserialize<decimal[]>(ref reader, options)!;
            return Bpm.From(speeds[0], speeds[^1]);
        }

        public override void Write(Utf8JsonWriter writer, Bpm value, JsonSerializerOptions options) => JsonSerializer.Serialize(writer, new[] { value.Min, value.Max }, options);
    }
}
