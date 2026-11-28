using MediatR;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class TierListBlendBuilder
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> CommunityModifiers =
        new Dictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pass"] = new Dictionary<string, double> { ["Pass Count"] = 2 },
            ["Score"] = new Dictionary<string, double> { ["Official Scores"] = 1, ["Scores"] = 2 },
            ["Popularity"] = new Dictionary<string, double> { ["Popularity"] = 1 },
            ["Chabala"] = new Dictionary<string, double> { ["Chabala"] = 1 },
            ["PG"] = new Dictionary<string, double> { ["PG"] = 1 },
            ["PUMBILITY"] = new Dictionary<string, double> { [PumbilitySource] = 1 }
        };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> PersonalizedModifiers =
        new Dictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Score"] = new Dictionary<string, double> { ["Projection"] = 1 },
            ["PUMBILITY"] = new Dictionary<string, double> { [PumbilitySource] = 1 }
        };

    private const string PumbilitySource = "PUMBILITY";

    private static readonly string[] StoredSources =
        { "Official Scores", "Scores", "Popularity", "Pass Count", "PG", "Chabala" };

    private readonly IChartRepository _charts;
    private readonly IMediator _mediator;
    private readonly IScoreProjector _projector;
    private readonly IScoreReader _scores;
    private readonly ITierListRepository _tierLists;
    private readonly ITitleRepository _titles;

    public TierListBlendBuilder(IMediator mediator, IChartRepository charts, IScoreProjector projector,
        ITierListRepository tierLists, ITitleRepository titles, IScoreReader scores)
    {
        _mediator = mediator;
        _charts = charts;
        _projector = projector;
        _tierLists = tierLists;
        _titles = titles;
        _scores = scores;
    }

    public static double CommunityWeightIn(IReadOnlyDictionary<string, double> modifiers)
    {
        return modifiers.Where(kv => StoredSources.Contains(kv.Key)).Sum(kv => kv.Value);
    }

    public static bool IsKnownLens(string lens)
    {
        return CommunityModifiers.ContainsKey(lens);
    }

    public static IReadOnlyDictionary<string, double> ModifiersFor(string lens, bool personalized)
    {
        return personalized && PersonalizedModifiers.TryGetValue(lens, out var mine)
            ? mine
            : CommunityModifiers[lens];
    }

    public async Task<BlendComputation> Compute(ChartType chartType, DifficultyLevel level, string lens,
        Guid? userId, MixEnum mix, CancellationToken cancellationToken)
    {
        var modifiers = ModifiersFor(lens, userId != null);
        var folderCharts =
            (await _charts.GetCharts(mix, level, chartType, cancellationToken: cancellationToken)).ToArray();

        var sources = new Dictionary<string, IReadOnlyDictionary<Guid, SongTierListEntry>>();
        var provisional = false;
        foreach (var sourceName in StoredSources)
        {
            if (!modifiers.TryGetValue(sourceName, out var weight) || weight <= 0) continue;
            var result = await _mediator.Send(new GetTierListWithFallbackQuery(sourceName, mix),
                cancellationToken);
            provisional |= result.IsProvisionalFallback;
            sources[sourceName] = result.Entries
                .GroupBy(e => e.ChartId)
                .ToDictionary(g => g.Key, g => g.First());
        }

        PumbilityComputation? pumbility = null;
        if (modifiers.ContainsKey(PumbilitySource))
        {
            pumbility = await ComputePumbility(chartType, level, mix, userId, folderCharts, cancellationToken);
            sources[PumbilitySource] = pumbility.Entries;
        }

        ProjectionComputation? projection = null;
        if (userId != null && modifiers.TryGetValue("Projection", out var projectionWeight) && projectionWeight > 0)
        {
            projection = await ComputeProjection(chartType, mix, userId.Value, folderCharts,
                cancellationToken);
            sources["Projection"] = projection.Entries;
        }

        return new BlendComputation(folderCharts, sources, modifiers, provisional, projection, pumbility);
    }

    public static SongTierListEntry Combine(string listName, Guid chartId,
        IReadOnlyDictionary<string, IReadOnlyDictionary<Guid, SongTierListEntry>> sources,
        IReadOnlyDictionary<string, double> modifiers)
    {
        var weightTotal = 0.0;
        var weightedScore = 0.0;
        foreach (var (sourceName, sourceEntries) in sources)
        {
            if (!modifiers.TryGetValue(sourceName, out var weight) || weight <= 0) continue;
            if (!sourceEntries.TryGetValue(chartId, out var entry) ||
                entry.Category == TierListCategory.Unrecorded) continue;
            weightTotal += weight;
            weightedScore += weight * ((int)entry.Category - 3);
        }

        if (weightTotal < .0001) return new SongTierListEntry(listName, chartId, TierListCategory.Unrecorded, 999999);

        var final = weightedScore / weightTotal;
        return new SongTierListEntry(listName, chartId,
            final < -2.5 ? TierListCategory.Overrated :
            final < -1.5 ? TierListCategory.VeryEasy :
            final < -.5 ? TierListCategory.Easy :
            final <= .5 ? TierListCategory.Medium :
            final <= 1.5 ? TierListCategory.Hard :
            final <= 2.5 ? TierListCategory.VeryHard :
            TierListCategory.Underrated, (int)(final * 100.0));
    }

    private async Task<PumbilityComputation> ComputePumbility(ChartType chartType, DifficultyLevel level,
        MixEnum mix, Guid? userId, IReadOnlyCollection<Chart> folderCharts, CancellationToken cancellationToken)
    {
        if (userId != null && mix.UsesPhoenix2Pumbility())
            return await ProjectedPumbility(chartType, mix, userId.Value, folderCharts, cancellationToken);

        var (peerKey, ownPool) = userId == null
            ? (PumbilityPeers.Community, null)
            : await ResolveViewerPeersAndPool(chartType, mix, userId.Value, cancellationToken);
        if (peerKey == null)
            return new PumbilityComputation(new Dictionary<Guid, SongTierListEntry>(),
                new Dictionary<Guid, int>(), 0);

        var folder = await _tierLists.GetPumbilityTierList(mix, chartType, level, peerKey, cancellationToken);
        if (ownPool == null || folder.Entries.Count == 0)
            return new PumbilityComputation(
                folder.Entries.ToDictionary(e => e.ChartId,
                    e => new SongTierListEntry(PumbilitySource, e.ChartId, e.Category, e.Order)),
                folder.Entries.ToDictionary(e => e.ChartId, e => e.Appearances),
                folder.PeerCount);

        var counts = folder.Entries.ToDictionary(e => e.ChartId,
            e => Math.Max(0, e.Appearances - (ownPool.Contains(e.ChartId) ? 1 : 0)));
        if (counts.Values.Sum() == 0)
            return new PumbilityComputation(new Dictionary<Guid, SongTierListEntry>(),
                new Dictionary<Guid, int>(), Math.Max(0, folder.PeerCount - 1));

        return new PumbilityComputation(
            TierListProcessor.ProcessIntoLogScaledTierList(PumbilitySource, counts)
                .ToDictionary(e => e.ChartId),
            counts,
            Math.Max(0, folder.PeerCount - 1));
    }

    private async Task<PumbilityComputation> ProjectedPumbility(ChartType chartType, MixEnum mix, Guid userId,
        IReadOnlyCollection<Chart> folderCharts, CancellationToken cancellationToken)
    {
        var catalog = (await _charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        var projection = await _projector.Project(new ScoreProjectionRequest(mix, chartType, userId,
                folderCharts.Select(c => new ProjectionTarget(c.Id, (int)c.Level)).ToArray(),
                ProjectionCompetitiveWindow, catalog),
            cancellationToken);
        if (projection.PeerPools is not { } pools)
            return new PumbilityComputation(new Dictionary<Guid, SongTierListEntry>(),
                new Dictionary<Guid, int>(), projection.Group?.Size ?? 0);

        var counts = folderCharts.ToDictionary(c => c.Id,
            c => pools.Charts.TryGetValue(c.Id, out var chart) ? chart.Holders : 0);
        if (counts.Values.Sum() == 0)
            return new PumbilityComputation(new Dictionary<Guid, SongTierListEntry>(), counts, pools.Peers.Count);

        return new PumbilityComputation(
            TierListProcessor.ProcessIntoLogScaledTierList(PumbilitySource, counts).ToDictionary(e => e.ChartId),
            counts,
            pools.Peers.Count);
    }

    public async Task<IReadOnlyList<int>> ProjectedPumbilityFolders(ChartType chartType, MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var catalog = (await _charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        var ofType = catalog.Values
            .Where(c => c.Type == chartType && (int)c.Level >= (int)PeerGroup.PumbilityPoolFloor)
            .Select(c => new ProjectionTarget(c.Id, (int)c.Level))
            .ToArray();
        if (ofType.Length == 0) return Array.Empty<int>();

        var projection = await _projector.Project(
            new ScoreProjectionRequest(mix, chartType, userId, ofType, ProjectionCompetitiveWindow, catalog),
            cancellationToken);
        if (projection.PeerPools is not { } pools) return Array.Empty<int>();

        return pools.Charts
            .Where(kv => kv.Value.Holders > 0 && catalog.ContainsKey(kv.Key))
            .Select(kv => (int)catalog[kv.Key].Level)
            .Where(level => level >= (int)PeerGroup.PumbilityPoolFloor)
            .Distinct()
            .OrderBy(level => level)
            .ToArray();
    }

    public async Task<string?> ResolveViewerPeers(ChartType chartType, MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        return (await ResolveViewerPeersAndPool(chartType, mix, userId, cancellationToken)).Key;
    }

    private async Task<(string? Key, IReadOnlySet<Guid>? Pool)> ResolveViewerPeersAndPool(ChartType chartType,
        MixEnum mix, Guid userId, CancellationToken cancellationToken)
    {
        if (mix.UsesPhoenix2Pumbility()) return (null, null);
        var pool = await ViewerPool(chartType, mix, userId, cancellationToken);
        var titleLevel = await _titles.GetCurrentTitleLevel(mix, userId, cancellationToken);
        return (PumbilityPeers.ForDifficultyTitleLevel((int)titleLevel), pool);
    }

    private async Task<IReadOnlySet<Guid>?> ViewerPool(ChartType chartType, MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var records = (await _scores.GetPlayerScoresInLevelRange(mix, new[] { userId }, chartType,
            DifficultyLevel.Min, DifficultyLevel.Max, cancellationToken)).ToArray();
        if (records.Length < PumbilityPeers.PoolSize) return null;

        var charts = (await _charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        return PumbilityPeers.TopPool(records
            .Where(r => charts.ContainsKey(r.ChartId))
            .Select(r => (r.ChartId,
                scoring.GetScore(charts[r.ChartId], r.Score, r.Plate ?? PhoenixPlate.RoughGame, r.IsBroken))));
    }

    public const double ProjectionCompetitiveWindow = 0.5;

    public const int MinProjectedCharts = 3;

    private async Task<ProjectionComputation> ComputeProjection(ChartType chartType, MixEnum mix, Guid userId,
        IReadOnlyCollection<Chart> folderCharts, CancellationToken cancellationToken)
    {
        var projection = await _projector.Project(new ScoreProjectionRequest(mix, chartType, userId,
                folderCharts.Select(c => new ProjectionTarget(c.Id, (int)c.Level)).ToArray(),
                ProjectionCompetitiveWindow),
            cancellationToken);
        var projected = projection.Scores.Count == 0
            ? projection.Scores
            : projection.Scores.Where(kv => (int)kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);

        if (projected.Count < MinProjectedCharts)
            return new ProjectionComputation(new Dictionary<Guid, SongTierListEntry>(), projected,
                projected.Count, folderCharts.Count, projection.PeerCount, projection.CompetitiveLevel,
                projection.MeanFreshness, projection.Group);

        var estimates = projected.ToDictionary(kv => kv.Key, kv => (double)(int)kv.Value);
        return new ProjectionComputation(
            TierListProcessor.ProcessIntoTierList("Projection", estimates)
                .ToDictionary(e => e.ChartId, e => e),
            projected,
            projected.Count,
            folderCharts.Count,
            projection.PeerCount,
            projection.CompetitiveLevel,
            projection.MeanFreshness,
            projection.Group);
    }
}

internal sealed record BlendComputation(
    IReadOnlyList<Chart> FolderCharts,
    IReadOnlyDictionary<string, IReadOnlyDictionary<Guid, SongTierListEntry>> Sources,
    IReadOnlyDictionary<string, double> Modifiers,
    bool IsProvisionalFallback,
    ProjectionComputation? Projection,
    PumbilityComputation? Pumbility);

internal sealed record PumbilityComputation(
    IReadOnlyDictionary<Guid, SongTierListEntry> Entries,
    IReadOnlyDictionary<Guid, int> Appearances,
    int PeerCount);

internal sealed record ProjectionComputation(
    IReadOnlyDictionary<Guid, SongTierListEntry> Entries,
    IReadOnlyDictionary<Guid, PhoenixScore> Scores,
    int ProjectedChartCount,
    int FolderChartCount,
    int PeerCount,
    double CompetitiveLevel,
    double MeanFreshness,
    PeerGroup? Peers = null);
