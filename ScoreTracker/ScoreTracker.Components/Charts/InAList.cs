using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record InAList
{
    public IReadOnlyCollection<ChartState> Said { get; init; } = [];

    public bool HasMarks { get; init; }

    public int? Twin { get; init; }

    public RenderFragment? Corner { get; init; }

    public IReadOnlyList<RenderFragment> Facts { get; init; } = [];

    public RenderFragment? Note { get; init; }

    public RenderFragment? Value { get; init; }

    public bool IsOfADraw { get; init; }

    public string? Also { get; init; }
}
