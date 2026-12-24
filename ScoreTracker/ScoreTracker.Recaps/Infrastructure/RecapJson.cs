using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScoreTracker.Recaps.Infrastructure;

internal static class RecapJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Write<T>(T value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    public static T? Read<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, Options);
    }
}
