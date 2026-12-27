using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record ToolNeed(Tone Tone, string Title, string Note, string Way, ToolAddress? Address)
{
    public Said? Since { get; init; }
}
