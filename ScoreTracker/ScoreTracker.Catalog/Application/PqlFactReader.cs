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
    private readonly PqlFactKeeper _everyMix;
    private readonly ChartFactReader _facts;
    private readonly IChartListRepository _lists;
    private readonly IPumbilityPoolReader _pools;

    public PqlFactReader(IChartRepository charts, ChartFactReader facts, IChartListRepository lists,
        IPumbilityPoolReader pools, PqlFactKeeper everyMix, IMemoryCache cache, IDateTimeOffsetAccessor clock)
    {
        _charts = charts;
        _facts = facts;
        _lists = lists;
        _pools = pools;
        _everyMix = everyMix;
        _cache = cache;
        _clock = clock;
    }

    public async Task<PqlMixes> GetMixes(IReadOnlyCollection<MixEnum> mixes, CancellationToken cancellationToken)
    {
        var catalog = await _charts.GetCatalog(cancellationToken);
        return mixes.Distinct().ToArray() is [var mix]
            ? await GetMix(mix, catalog, cancellationToken)
            : await _everyMix.Get(catalog, mixes, cancellationToken);
    }

    private async Task<PqlMixes> GetMix(MixEnum mix, ChartCatalog catalog, CancellationToken cancellationToken)
    {
        var charts = catalog.In(mix);
        if (_cache.TryGetValue(PqlMixes.CacheKey(mix), out LaidOut? kept) && kept!.From == charts) return kept.Facts;

        var life = _facts.UntilNextRecount();
        var facts = new PqlMixes(await LayOut(catalog, [mix], cancellationToken), [mix]);
        _cache.Set(PqlMixes.CacheKey(mix), new LaidOut(charts, facts), life);
        return facts;
    }

    public async Task<PqlSheet> LayOut(ChartCatalog catalog, IReadOnlyCollection<MixEnum> mixes,
        CancellationToken cancellationToken)
    {
        var steps = await _facts.GetSteps(cancellationToken);
        var community = new Dictionary<MixEnum, CommunityFacts>();
        foreach (var mix in mixes) community[mix] = await _facts.GetCommunity(mix, cancellationToken);
        var lineages = mixes.Count == 1
            ? catalog.In(mixes.Single()).Keys.Select(chartId => catalog.Find(chartId)!)
            : catalog.Charts;
        var charts = new List<PqlChart>();
        foreach (var lineage in lineages)
        {
            var life = lineage.On.Where(chart => !chart.IsGhost).ToArray();
            var (picks, nps) = steps(lineage.Id);
            var skills = picks.Select(BadgeLabels.DisplayName).ToArray();
            charts.AddRange(life.Where(chart => community.ContainsKey(chart.Mix)).InReadingOrder(chart => chart.Mix)
                .Select(chart => With(chart, community[chart.Mix]) with { Life = life, Skills = skills, Nps = nps }));
        }

        return new PqlSheet(charts, BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName)
            .Union(charts.SelectMany(chart => chart.Skills)).ToArray(), PqlHistory.Of(catalog));
    }

    public Task<PqlPlayer> GetPlayer(PqlMixes mixes, Guid userId, IReadOnlyCollection<PqlField> asked,
        CancellationToken cancellationToken)
    {
        return GetPlayer(mixes.Each, userId, asked, cancellationToken);
    }

    public Task<PqlPlayer> GetPlayersRecord(IReadOnlyCollection<MixEnum> mixes, Guid userId, CancellationToken cancellationToken)
    {
        return GetPlayer(mixes, userId, [PqlFields.SavedIn, PqlFields.CountsIn, PqlFields.Passed, PqlFields.PassedOn], cancellationToken);
    }

    private async Task<PqlPlayer> GetPlayer(IReadOnlyCollection<MixEnum> mixes, Guid userId, IReadOnlyCollection<PqlField> asked,
        CancellationToken cancellationToken)
    {
        var player = PqlPlayer.Nobody;
        var asksElsewhere = asked.Contains(PqlFields.PassedOn);
        if (asksElsewhere || asked.Any(field => field.AsksAboutTheBest))
        {
            var bests = await _facts.GetBests(asksElsewhere ? Enum.GetValues<MixEnum>() : mixes, userId,
                cancellationToken);
            player = player with { Bests = Dated(bests), PassedOn = asksElsewhere ? PassedOn(bests) : player.PassedOn };
        }

        if (asked.Contains(PqlFields.CountsIn))
        {
            var pools = new Dictionary<MixEnum, IReadOnlySet<Guid>>();
            foreach (var mix in mixes.Where(mix => player.Bests.GetValueOrDefault(mix) is not { Count: 0 }))
                pools[mix] = await _pools.GetChartsInPool(mix, userId, cancellationToken);
            player = player with { Pumbility = pools };
        }

        if (!asked.Contains(PqlFields.SavedIn)) return player;

        var saved = (await _lists.GetSavedChartsByUser(userId, cancellationToken))
            .ToLookup(chart => chart.ListType, chart => chart.ChartId);
        return player with
        {
            ToDo = saved[ChartListType.ToDo].ToHashSet(), Favorites = saved[ChartListType.Favorite].ToHashSet()
        };
    }

    private static PqlChart With(Chart chart, CommunityFacts community)
    {
        var scoringLevels = chart.Mix.UsesLegacyScoring() ? community.VoteRatings : community.ScoringLevels;
        return new PqlChart(chart, [], [], null, TierOf(community.PassDifficulty, chart.Id),
            TierOf(community.ScoreDifficulty, chart.Id),
            scoringLevels.TryGetValue(chart.Id, out var level) ? level : null);
    }

    private IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PqlBest>> Dated(
        IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>> bests)
    {
        var today = _clock.Now.UtcDateTime.Date;
        return bests.ToDictionary(mix => mix.Key, mix => (IReadOnlyDictionary<Guid, PqlBest>)mix.Value.ToDictionary(
            best => best.Key, best => new PqlBest(best.Value.Passed,
                best.Value.PhoenixGrade is { } grade
                    ? PqlFields.GradeNames[grade]
                    : best.Value.LegacyGrade?.ToString(), best.Value.PhoenixScore,
                best.Value.PhoenixPlate, (today - best.Value.RecordedOn.UtcDateTime.Date).Days)));
    }

    private static IReadOnlyDictionary<Guid, IReadOnlyList<string>> PassedOn(
        IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>> bests)
    {
        return bests.Where(mix => mix.Value.Count > 0).OrderBy(mix => mix.Key.DisplayOrder())
            .Select(mix => (Name: PqlFields.MixNames[mix.Key], Bests: mix.Value))
            .SelectMany(mix => mix.Bests.Where(best => best.Value.Passed).Select(best => (ChartId: best.Key, mix.Name)))
            .GroupBy(pass => pass.ChartId, pass => pass.Name)
            .ToDictionary(passes => passes.Key, passes => (IReadOnlyList<string>)passes.ToArray());
    }

    private static TierListCategory? TierOf(IReadOnlyDictionary<Guid, TierListCategory> tiers, Guid chartId)
    {
        return tiers.TryGetValue(chartId, out var tier) ? tier : null;
    }

    private sealed record LaidOut(IReadOnlyDictionary<Guid, Chart> From, PqlMixes Facts);
}
