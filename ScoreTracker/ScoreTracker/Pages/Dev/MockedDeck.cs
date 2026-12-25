using System.Text.Json;

namespace ScoreTracker.Web.Pages.Dev;

public static class MockedDeck
{
    public static JsonElement? SlideOf(JsonElement told, string id)
    {
        return told.GetProperty("slides").EnumerateArray().Select(slide => (JsonElement?)slide)
            .FirstOrDefault(slide => slide!.Value.GetProperty("id").GetString() == id);
    }

    public static JsonElement? FactsOf(JsonElement told, string name)
    {
        return told.TryGetProperty("facts", out var facts) && facts.TryGetProperty(name, out var found)
                                                           && found.ValueKind != JsonValueKind.Null
            ? found
            : null;
    }

    public static IEnumerable<JsonElement> LinesOf(JsonElement slide)
    {
        return slide.GetProperty("say").GetProperty("lines").EnumerateArray();
    }

    public static string TextOf(JsonElement line)
    {
        return line.GetProperty("k").GetString()!;
    }

    public static string? Text(JsonElement from, string name)
    {
        return from.TryGetProperty(name, out var text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null;
    }

    public static T Named<T>(string name) where T : struct, Enum
    {
        return Enum.Parse<T>(string.Concat(name.Where(letter => char.IsAsciiLetterOrDigit(letter))), true);
    }
}
