using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ScoreTracker.Tests.Api;

internal static class JsonApproval
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static void AssertWireShape(string expectedJson, IActionResult result)
    {
        var actual = result switch
        {
            ContentResult c => Reindent(c.Content ?? string.Empty),
            JsonResult j => JsonSerializer.Serialize(j.Value, Wire),
            ObjectResult o => JsonSerializer.Serialize(o.Value, Wire),
            _ => throw new InvalidOperationException($"Unexpected action result type {result.GetType().Name}")
        };
        Assert.Equal(Normalize(expectedJson), Normalize(actual));
    }

    private static string Normalize(string json)
    {
        return json.Replace("\r\n", "\n").Trim();
    }

    private static string Reindent(string json)
    {
        return JsonSerializer.Serialize(JsonSerializer.Deserialize<JsonElement>(json), Wire);
    }
}
