using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ChartIntelligence.Domain;

internal static class ChartVerdictService
{
    internal const int PassBandMinimumPasses = 20;

    internal const int YieldKneeScore = 975_000;

    internal const int YieldKneeMinimumPassesPerLevel = ChartEvidenceThresholds.MinimumPerCompetitiveLevel;

    internal const double LetterWallMinimumJump = 0.25;

    internal const int PlateResidualMinimumClears = 50;

    internal const double FingerprintMinimumCoverage = 0.25;

    internal const double SustainedTensionFraction = 0.6;

    internal const double CruxMinimumPeakiness = 0.7;

    public static IReadOnlyList<ChartVerdictFacet> ComputeFacets(ChartVerdictInputs inputs)
    {
        var facets = new List<ChartVerdictFacet>();
        if (PassVsScore(inputs) is { } passVsScore) facets.Add(passVsScore);
        if (LetterWall(inputs) is { } wall) facets.Add(wall);
        if (YieldKnee(inputs) is { } knee) facets.Add(knee);
        if (StyleFingerprint(inputs) is { } style) facets.Add(style);
        if (Crux(inputs) is { } crux) facets.Add(crux);
        if (PassBand(inputs) is { } band) facets.Add(band);
        if (PlateResidual(inputs) is { } plates) facets.Add(plates);
        if (History(inputs) is { } history) facets.Add(history);
        facets.Add(new PopulationVerdict(inputs.ScoresTracked,
            inputs.ScoresTracked == 0 ? 0 : (double)inputs.PassCount / inputs.ScoresTracked));
        return facets;
    }

    private static PassVsScoreVerdict? PassVsScore(ChartVerdictInputs inputs)
    {
        if (Recorded(inputs.PassTier) is not { } pass || Recorded(inputs.ScoreTier) is not { } score)
            return null;
        return pass == TierListCategory.Medium && score == TierListCategory.Medium
            ? null
            : new PassVsScoreVerdict(pass, score);

        static TierListCategory? Recorded(TierListCategory? tier)
        {
            return tier is null or TierListCategory.Unrecorded ? null : tier;
        }
    }

    private static LetterWallVerdict? LetterWall(ChartVerdictInputs inputs)
    {
        if (inputs.LetterPercentiles == null || inputs.LetterPercentiles.Count < 2) return null;
        var ordered = inputs.LetterPercentiles.OrderBy(kv => kv.Key).ToArray();
        var wallGrade = default(ParagonLevel);
        var biggestJump = 0.0;
        for (var i = 1; i < ordered.Length; i++)
        {
            var jump = ordered[i].Value - ordered[i - 1].Value;
            if (jump <= biggestJump) continue;
            biggestJump = jump;
            wallGrade = ordered[i].Key;
        }

        return biggestJump >= LetterWallMinimumJump ? new LetterWallVerdict(wallGrade, biggestJump) : null;
    }

    private static YieldKneeVerdict? YieldKnee(ChartVerdictInputs inputs)
    {
        var populated = inputs.PassCountByLevel
            .Where(l => l.Passes >= YieldKneeMinimumPassesPerLevel)
            .Select(l => l.Level)
            .ToHashSet();
        var ordered = inputs.ScoreAverageByLevel
            .Where(l => populated.Contains(l.Level))
            .OrderBy(l => l.Level)
            .ToArray();
        if (ordered.Length < 2) return null;
        if (ordered[0].AverageScore >= YieldKneeScore) return null;
        var knee = ordered.FirstOrDefault(l => l.AverageScore >= YieldKneeScore);
        return knee == null ? null : new YieldKneeVerdict(knee.Level);
    }

    private static StyleFingerprintVerdict? StyleFingerprint(ChartVerdictInputs inputs)
    {
        var top = inputs.BadgeWeights.Values
            .Where(b => b.Coverage >= FingerprintMinimumCoverage)
            .OrderByDescending(b => b.Coverage)
            .ThenBy(b => b.Badge, StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .Select(b => new BadgeCoverageRecord(b.Badge, b.DisplayName, b.Coverage))
            .ToArray();
        if (top.Length == 0) return null;
        return new StyleFingerprintVerdict(top,
            inputs.TensionFraction is { } tension && tension >= SustainedTensionFraction);
    }

    private static CruxVerdict? Crux(ChartVerdictInputs inputs)
    {
        if (inputs.Crux is not { Peakiness: { } peakiness } crux) return null;
        if (peakiness < CruxMinimumPeakiness || crux.Badges.Count == 0) return null;
        return new CruxVerdict(
            crux.Badges.Take(2).Select(b => new BadgeCoverageRecord(b.Badge, b.DisplayName, b.Coverage)).ToArray(),
            peakiness, crux.Position, crux.DurationSeconds);
    }

    private static PassBandVerdict? PassBand(ChartVerdictInputs inputs)
    {
        var totalPasses = inputs.PassCountByLevel.Sum(l => l.Passes);
        if (totalPasses < PassBandMinimumPasses) return null;
        var passerLevels = inputs.PassCountByLevel
            .OrderBy(l => l.Level)
            .SelectMany(l => Enumerable.Repeat(l.Level, l.Passes))
            .ToArray();
        var lower = passerLevels[(passerLevels.Length - 1) / 4];
        var upper = passerLevels[(passerLevels.Length - 1) * 3 / 4];
        return new PassBandVerdict(lower, upper);
    }

    private static PlateResidualVerdict? PlateResidual(ChartVerdictInputs inputs)
    {
        if (inputs.ClearPlates.Count < PlateResidualMinimumClears || inputs.MedianClearScore is not { } median)
            return null;
        var plates = inputs.ClearPlates.OrderBy(p => p).ToArray();
        var medianPlate = plates[(plates.Length - 1) / 2];
        var expected = ScoringConfiguration.ExpectedPlateForScore(median);
        var steps = (int)medianPlate - (int)expected;
        return Math.Abs(steps) < 1 ? null : new PlateResidualVerdict(steps);
    }

    private static readonly MixEnum[] RemovalEra = { MixEnum.Prime2, MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 };

    private static HistoryVerdict? History(ChartVerdictInputs inputs)
    {
        if (inputs.MixLevels.Count == 0) return null;
        var levelsChanged = inputs.MixLevels.Select(l => l.Level).Distinct().Count() > 1;
        if (inputs.DebutMix == inputs.CurrentMix && !levelsChanged) return null;
        return new HistoryVerdict(inputs.DebutMix,
            inputs.MixLevels.Select(l => new MixLevelRecord(l.Mix, l.Level, l.AddedIn)).ToArray(),
            HistoryEvents(inputs.MixLevels, inputs.MixReleases ?? new Dictionary<MixEnum, VersionStamp>()));
    }

    private static IReadOnlyList<ChartHistoryEvent> HistoryEvents(IReadOnlyList<MixLevel> levels,
        IReadOnlyDictionary<MixEnum, VersionStamp> releases)
    {
        var events = new List<ChartHistoryEvent>();
        var previous = levels[0];
        events.Add(new ChartHistoryEvent(previous.Mix, ChartHistoryEventKind.Debuted, previous.AddedIn,
            previous.Level, 0));
        foreach (var entry in levels.Skip(1))
        {
            MixEnum? skipped = RemovalEra
                .Where(mix => mix.DisplayOrder() > previous.Mix.DisplayOrder() && mix.DisplayOrder() < entry.Mix.DisplayOrder())
                .Select(mix => (MixEnum?)mix)
                .FirstOrDefault();
            var removed = false;
            if (skipped is { } gap)
            {
                events.Add(new ChartHistoryEvent(gap, ChartHistoryEventKind.Removed, releases.GetValueOrDefault(gap), null, 0));
                removed = true;
            }
            else if (RemovalEra.Contains(entry.Mix) && entry.AddedIn != null
                     && releases.TryGetValue(entry.Mix, out var release) && entry.AddedIn.SortOrder > release.SortOrder)
            {
                events.Add(new ChartHistoryEvent(entry.Mix, ChartHistoryEventKind.Removed, release, null, 0));
                removed = true;
            }

            var delta = entry.Level - previous.Level;
            if (removed)
                events.Add(new ChartHistoryEvent(entry.Mix, ChartHistoryEventKind.Revived, entry.AddedIn, entry.Level,
                    delta));
            else if (delta != 0)
                events.Add(new ChartHistoryEvent(entry.Mix, ChartHistoryEventKind.Rerated, entry.AddedIn, entry.Level,
                    delta));
            previous = entry;
        }

        return events;
    }
}
