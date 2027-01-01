using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal static class ChartResults
{
    public static ChartSearchResult Of(Chart chart, StepFacts steps, CommunityFacts community, PlayerBest? best = null,
        ChartScoreAggregate? count = null)
    {
        var id = chart.Id;
        var badges = steps.Picks
            .Select(k => new ChartBadge(k, BadgeLabels.DisplayName(k), BadgeLabels.CategoryFor(k)))
            .ToArray();

        return new ChartSearchResult(
            chart,
            chart.OriginalMix,
            badges,
            steps.Nps,
            community.PassDifficulty.TryGetValue(id, out var pass) ? pass : null,
            community.ScoreDifficulty.TryGetValue(id, out var score) ? score : null,
            community.CommunityVote.TryGetValue(id, out var vote) ? vote : null,
            community.ScoringLevels.TryGetValue(id, out var level) ? level : null,
            community.VoteRatings.TryGetValue(id, out var rating) ? rating : null,
            count?.Count ?? 0,
            count?.PgCount ?? 0,
            StateOf(best));
    }

    public static ChartSearchMyState? StateOf(PlayerBest? best)
    {
        return best == null
            ? null
            : new ChartSearchMyState(best.PhoenixScore, best.PhoenixGrade, best.PhoenixPlate, best.LegacyGrade,
                best.LegacyScore, best.IsBroken, best.Passed, best.RecordedOn, best.Judgements);
    }

    public static List<ChartSearchResult> WithCounts(IEnumerable<ChartSearchResult> rows,
        IReadOnlyDictionary<Guid, ChartScoreAggregate> counts)
    {
        return rows.Select(r =>
        {
            var count = counts.GetValueOrDefault(r.Chart.Id);
            return r with { ScoreCount = count?.Count ?? 0, PgCount = count?.PgCount ?? 0 };
        }).ToList();
    }
}
