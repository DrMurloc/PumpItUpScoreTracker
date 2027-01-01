using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class PqlFactReader
{
    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ChartFactReader _facts;
    private readonly IChartListRepository _lists;
    private readonly IPumbilityPoolReader _pools;
    private readonly IMixVersionRepository _versions;

    public PqlFactReader(IChartRepository charts, IMixVersionRepository versions, ChartFactReader facts,
        IChartListRepository lists, IPumbilityPoolReader pools, IMemoryCache cache, IDateTimeOffsetAccessor clock)
    {
        _charts = charts;
        _versions = versions;
        _facts = facts;
        _lists = lists;
        _pools = pools;
        _cache = cache;
        _clock = clock;
    }

    public async Task<PqlMix> GetMix(MixEnum mix, CancellationToken cancellationToken)
    {
        var catalog = await _charts.GetCatalog(cancellationToken);
        var charts = catalog.In(mix);
        if (_cache.TryGetValue(PqlMix.CacheKey(mix), out LaidOut? kept) && kept!.From == charts) return kept.Facts;

        var life = _facts.UntilNextRecount();
        var facts = await LayOut(mix, catalog, cancellationToken);
        _cache.Set(PqlMix.CacheKey(mix), new LaidOut(charts, facts), life);
        return facts;
    }

    private async Task<PqlMix> LayOut(MixEnum mix, ChartCatalog catalog, CancellationToken cancellationToken)
    {
        var charts = await _charts.GetCharts(mix, cancellationToken: cancellationToken);
        var versions = await _versions.GetVersions(mix, cancellationToken);
        var steps = await _facts.GetSteps(cancellationToken);
        var community = await _facts.GetCommunity(mix, cancellationToken);
        var scoringLevels = mix.UsesLegacyScoring() ? community.VoteRatings : community.ScoringLevels;
        var facts = charts.Select(chart =>
        {
            var (picks, nps) = steps(chart.Id);
            return new PqlChart(chart, picks.Select(BadgeLabels.DisplayName).ToArray(), nps,
                TierOf(community.PassDifficulty, chart.Id), TierOf(community.ScoreDifficulty, chart.Id),
                scoringLevels.TryGetValue(chart.Id, out var level) ? level : null);
        }).ToArray();
        return new PqlMix(mix, facts, versions.Select(version => version.Version).ToArray(),
            BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName).Union(facts.SelectMany(chart => chart.Skills))
                .ToArray(), YearsOfTheMixes(catalog), OldNamesIn(catalog));
    }

    private static IReadOnlySet<LegacySlot> OldNamesIn(ChartCatalog catalog)
    {
        return catalog.Charts.SelectMany(chart => chart.On).Select(chart => chart.Slot).OfType<LegacySlot>().ToHashSet();
    }

    private static IReadOnlyDictionary<MixEnum, int> YearsOfTheMixes(ChartCatalog catalog)
    {
        return Enum.GetValues<MixEnum>().Select(mix => (Mix: mix, First: catalog.VersionsOf(mix).Min(version => version.ReleaseDate)))
            .Where(mix => mix.First != null).ToDictionary(mix => mix.Mix, mix => mix.First!.Value.Year);
    }

    public async Task<PqlPlayer> GetPlayer(MixEnum mix, Guid userId, IReadOnlyCollection<PqlField> asked,
        CancellationToken cancellationToken)
    {
        var player = PqlPlayer.Nobody;
        if (asked.Any(field => field.AboutThePlayer && field != PqlFields.SavedIn && field != PqlFields.CountsIn))
            player = player with { Bests = await GetBests(mix, userId, cancellationToken) };
        if (asked.Contains(PqlFields.CountsIn))
            player = player with { Pumbility = await _pools.GetChartsInPool(mix, userId, cancellationToken) };
        if (!asked.Contains(PqlFields.SavedIn)) return player;

        var saved = (await _lists.GetSavedChartsByUser(userId, cancellationToken))
            .ToLookup(chart => chart.ListType, chart => chart.ChartId);
        return player with
        {
            ToDo = saved[ChartListType.ToDo].ToHashSet(), Favorites = saved[ChartListType.Favorite].ToHashSet()
        };
    }

    private async Task<IReadOnlyDictionary<Guid, PqlBest>> GetBests(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var today = _clock.Now.UtcDateTime.Date;
        return (await _facts.GetBests(mix, userId, cancellationToken)).ToDictionary(best => best.Key,
            best => new PqlBest(best.Value.Passed,
                best.Value.PhoenixGrade is { } grade
                    ? PqlFields.GradeNames[grade]
                    : best.Value.LegacyGrade?.ToString(), best.Value.PhoenixScore,
                best.Value.PhoenixPlate, (today - best.Value.RecordedOn.UtcDateTime.Date).Days));
    }

    private static TierListCategory? TierOf(IReadOnlyDictionary<Guid, TierListCategory> tiers, Guid chartId)
    {
        return tiers.TryGetValue(chartId, out var tier) ? tier : null;
    }

    private sealed record LaidOut(IReadOnlyDictionary<Guid, Chart> From, PqlMix Facts);
}
