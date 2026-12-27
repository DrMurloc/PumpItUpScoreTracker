using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record Said(string Words, DateTimeOffset? At = null, TimeStyle As = TimeStyle.Ago);
