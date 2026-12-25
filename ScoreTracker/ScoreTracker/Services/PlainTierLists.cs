using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public sealed record PlainTierFolders(ChartTypeCategory Type, IReadOnlyList<int> Levels);

public sealed record PlainTierSection(TierListCategory Tier, IReadOnlyList<Chart> Charts);

public sealed record PlainTierList(ChartTypeCategory Folder, int Level, IReadOnlyList<PlainTierSection> Sections,
    IReadOnlyList<int> NextDoor);

public sealed class PlainTierLists
{
    private readonly IMemoryCache _cache;
    private readonly IMediator _mediator;
    private readonly Dictionary<(MixEnum Mix, ChartTypeCategory Folder, int Level), PlainTierList?> _read = new();

    public PlainTierLists(IMediator mediator, IMemoryCache cache)
    {
        _mediator = mediator;
        _cache = cache;
    }

    public async Task<IReadOnlyList<PlainTierFolders>> Folders(MixEnum mix, CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring()) return Array.Empty<PlainTierFolders>();

        return (await _mediator.Send(new GetChartsQuery(mix), cancellationToken))
            .GroupBy(c => c.Type.Category())
            .OrderBy(g => g.Key)
            .Select(g => new PlainTierFolders(g.Key,
                g.Select(c => (int)c.Level).Distinct().OrderBy(level => level).ToArray()))
            .ToArray();
    }

    public async Task<PlainTierList?> Folder(MixEnum mix, string? folder, int level,
        CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring() || !ChartTypeCategories.TryParse(folder, out var type)) return null;
        if (_read.TryGetValue((mix, type, level), out var read)) return read;

        return _read[(mix, type, level)] = await Read(mix, type, level, cancellationToken);
    }

    private async Task<PlainTierList?> Read(MixEnum mix, ChartTypeCategory type, int level,
        CancellationToken cancellationToken)
    {
        var charts = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken))
            .Where(c => c.Type.Category() == type)
            .ToLookup(c => (int)c.Level);
        if (!charts.Contains(level)) return null;

        var inFolder = charts[level].ToDictionary(c => c.Id);
        var ranked = await _mediator.Send(
            new GetBlendedTierListQuery(type.TypeOn(mix), level, "Pass", false, Mix: mix), cancellationToken);
        var scoringLevels = await ScoringLevels(mix, cancellationToken);
        var sections = TierListSections
            .ByTier(ranked.Entries.Where(e => inFolder.ContainsKey(e.ChartId)), scoringLevels)
            .Select(g => new PlainTierSection(g.Key, g.Select(e => inFolder[e.ChartId]).ToArray()))
            .ToArray();
        return new PlainTierList(type, level, sections,
            new[] { level - 1, level + 1 }.Where(charts.Contains).ToArray());
    }

    private async Task<IDictionary<Guid, double>> ScoringLevels(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix(nameof(PlainTierLists), mix, "ScoringLevels"), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return _mediator.Send(new GetChartScoringLevelsQuery(mix), cancellationToken);
        }))!;
    }
}
