using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record SessionPlay(int At, RecentSessionsPage.ScoreEventRecord Play, Chart Chart)
{
    private const double WorthSaying = .05;
    private const HighlightFlags NoLongerEarned = HighlightFlags.TitleProgress;

    public HighlightFlags Flags { get; init; }

    public HighlightDetail? Detail { get; init; }

    public int? OverPhoenix { get; init; }

    public int? PlaceInFolder { get; init; }

    public bool HasEarlierPlays { get; init; }

    public int TriesToPass { get; init; }

    public bool WasPlayedInAnEarlierSession { get; init; }

    public DateOnly? FirstTriedOn { get; init; }

    public DateOnly? FirstPassedOn { get; init; }

    public bool WasPassedEarlierInTheSession { get; init; }

    public int? BestSoFar { get; init; }

    public bool IsBroken => Play.IsBroken || Play.IsStageBroken;

    public PhoenixPlate? Plate => Enum.TryParse<PhoenixPlate>(Play.Plate, out var plate) ? plate : null;

    public bool IsHighlight => (Flags & ~NoLongerEarned) != HighlightFlags.None;

    public int By => Play is { Classification: ScoreEventClassification.Upscore, Score: { } score, PreviousBest: { } best } ? score - best : 0;

    public bool IsABetterPlate => Is(PlayKind.Upscores) && By == 0 && Plate != null;

    public ScoreOnChart? Measured => !IsBroken && Play.Score is { } score && !Chart.Mix.UsesLegacyScoring() ? new ScoreOnChart(Chart.Id, score) : null;

    public double? Rates => Detail?.CompetitiveBaseline is { } level && !IsBroken && Play.Score is { } score && Chart.Type != ChartType.CoOp
        && ScoringConfiguration.CalculateFungScore(Chart.Level, PhoenixScore.From(score), Chart.Type) is var rated && rated - level >= WorthSaying ? rated : null;

    public bool Is(PlayKind kind) => kind switch
    {
        PlayKind.Highlights => IsHighlight,
        PlayKind.NewPasses => Play.Classification == ScoreEventClassification.NewPass,
        PlayKind.Upscores => Play.Classification == ScoreEventClassification.Upscore,
        PlayKind.PlayedBefore => WasPlayedInAnEarlierSession,
        PlayKind.Breaks => IsBroken,
        _ => true
    };
}
