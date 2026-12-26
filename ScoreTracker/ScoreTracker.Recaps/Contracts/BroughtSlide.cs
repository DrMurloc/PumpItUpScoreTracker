using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BroughtSlide(MixEnum Mix, int PassedCharts)
{
    public int? Plays { get; init; }

    public DateOnly? Since { get; init; }

    public bool IsUndefeated { get; init; }

    public IReadOnlyList<ScoreOnAMix> ChartsByName { get; init; } = Array.Empty<ScoreOnAMix>();

    public int? ChartsOnRise { get; init; }

    public int? Titles { get; init; }

    public int? PerfectGames { get; init; }
}
