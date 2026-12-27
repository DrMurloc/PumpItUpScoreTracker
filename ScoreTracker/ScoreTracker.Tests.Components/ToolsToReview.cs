using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.Components;

internal static class ToolsToReview
{
    public static readonly DateTimeOffset Registered = new(2026, 8, 8, 12, 0, 0, TimeSpan.Zero);

    public static ToolRecord Tool(string name, int players = 0) => new(Guid.NewGuid(), Guid.NewGuid(), "KAIJU7", name, "Plans a set night.", "https://tool.example/", ToolVisibility.Private, true, WebhookMode.None, null, Array.Empty<MixEnum>(),
        players, Registered, null, null, null, null, false, false, "https://github.com/kaiju7/tool", "kaiju7", Registered, true, "123456789012345678", "kaiju.seven", ToolKind.Integrated, true, false);

    public static ToolRecord Waiting(string name, int players = 0) => Tool(name, players) with { Visibility = ToolVisibility.PendingApproval };
}
