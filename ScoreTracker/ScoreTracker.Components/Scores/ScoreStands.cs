using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record ScoreStands(ScoreWords Words, double? GreatCosts, RenderFragment Award)
{
    public RenderFragment? Letters { get; init; }

    public string? Placeholder { get; init; }
}
