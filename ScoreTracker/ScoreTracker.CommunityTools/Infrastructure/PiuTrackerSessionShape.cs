using System.Text.Json;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal static class PiuTrackerSessionShape
{
    public static readonly Guid ToolId = Domain.GrandfatheredTools.PiuTracker;

    public static bool Applies(Guid toolId)
    {
        return toolId == ToolId;
    }

    public static Uri Endpoint(Uri configuredUrl, string gameTag)
    {
        var parts = gameTag.Split('#');
        var gameId = parts[0].Trim();
        var number = parts.Length > 1 ? parts[^1].Trim() : string.Empty;
        return new Uri($"{configuredUrl.ToString().TrimEnd('/')}/{Uri.EscapeDataString(gameId)}/" +
                       Uri.EscapeDataString(number));
    }

    public static string Body(string sid)
    {
        return JsonSerializer.Serialize(new { sid });
    }
}
