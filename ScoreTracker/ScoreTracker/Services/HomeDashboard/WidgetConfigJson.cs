using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScoreTracker.Web.Services.HomeDashboard;

public static class WidgetConfigJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static T Read<T>(string? configJson) where T : new()
    {
        if (string.IsNullOrWhiteSpace(configJson)) return new T();
        try
        {
            return JsonSerializer.Deserialize<T>(configJson, Options) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }

    public static string Write<T>(T config)
    {
        return JsonSerializer.Serialize(config, Options);
    }
}
