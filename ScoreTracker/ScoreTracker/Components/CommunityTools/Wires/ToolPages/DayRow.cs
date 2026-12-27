using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record DayRow(DayThatRan Day, RenderFragment Name);
