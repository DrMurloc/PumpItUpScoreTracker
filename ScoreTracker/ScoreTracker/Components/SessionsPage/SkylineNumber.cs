using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;

namespace ScoreTracker.Web.Components.SessionsPage;

public enum NumberKind
{
    Pumbility,
    World,
    SinglesLevel,
    DoublesLevel
}

public sealed record SkylineNumber(NumberKind Kind, double Value)
{
    public double By { get; init; }

    public double? From { get; init; }

    public IReadOnlyList<WayStep> Way { get; init; } = [];

    public IReadOnlyList<ClimbStep> Steps => Way.Select(step => new ClimbStep(step.Before, step.After)).ToArray();

    public double Low { get; init; }

    public double High { get; init; }

    public Phoenix2PumbilityLevel? Level { get; init; }

    public string? Board { get; init; }

    public DateTimeOffset? BoardOf { get; init; }

    public int Whole { get; init; }

    public bool IsNewWhole { get; init; }

    public SkylineSession? Since { get; init; }
}
