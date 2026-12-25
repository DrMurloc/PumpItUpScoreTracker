using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record InAList
{
    public IReadOnlyCollection<ChartState> Said { get; init; } = [];

    public bool HasMarks { get; init; }

    public RenderFragment? Corner { get; init; }

    public IReadOnlyList<RenderFragment> Facts { get; init; } = [];

    public RenderFragment? Note { get; init; }
}
