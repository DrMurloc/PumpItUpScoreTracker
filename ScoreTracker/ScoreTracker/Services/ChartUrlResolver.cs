using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public sealed record ChartUrlResolution(Guid ChartId, string CanonicalPath, MixEnum Mix);

public sealed class ChartUrlResolver
{
    public const MixEnum DefaultMix = ChartHome.DefaultMix;

    private static readonly IReadOnlyDictionary<string, MixEnum> MixesBySlug =
        Enum.GetValues<MixEnum>().ToDictionary(ChartSlugs.MixSlug, m => m);

    private static readonly MixEnum[] NewestFirst =
        Enum.GetValues<MixEnum>().OrderByDescending(m => m.DisplayOrder()).ToArray();

    private readonly IMemoryCache _cache;
    private readonly IMediator _mediator;

    public ChartUrlResolver(IMediator mediator, IMemoryCache cache)
    {
        _mediator = mediator;
        _cache = cache;
    }

    public async Task<Chart?> FindChart(Guid chartId, MixEnum preferredMix,
        CancellationToken cancellationToken)
    {
        var chart = await FindInMix(preferredMix, chartId, cancellationToken);
        if (chart == null)
            foreach (var mix in NewestFirst)
            {
                if (mix == preferredMix) continue;
                chart = await FindInMix(mix, chartId, cancellationToken);
                if (chart != null) break;
            }

        return chart;
    }

    public async Task<string?> CanonicalPathFor(Guid chartId, MixEnum defaultMix,
        CancellationToken cancellationToken)
    {
        var chart = await CanonicalChart(chartId, defaultMix, cancellationToken);
        return chart == null ? null : ChartSlugs.CanonicalPath(chart);
    }

    public async Task<Chart?> CanonicalChart(Guid chartId, MixEnum defaultMix,
        CancellationToken cancellationToken)
    {
        var current = await FindInMix(defaultMix, chartId, cancellationToken);
        if (current != null) return current;

        var any = await FindChart(chartId, defaultMix, cancellationToken);
        if (any == null) return null;
        return await FindInMix(any.OriginalMix, chartId, cancellationToken) ?? any;
    }

    public async Task<ChartUrlResolution?> ResolveHistorical(string mixSlug, string songSlug,
        string difficultySlug, MixEnum defaultMix, CancellationToken cancellationToken)
    {
        if (!MixesBySlug.TryGetValue(mixSlug.ToLowerInvariant(), out var mix)) return null;
        var song = songSlug.ToLowerInvariant();
        var difficulty = difficultySlug.ToLowerInvariant();
        var match = OnePerAddress((await Charts(mix, cancellationToken))
                .Where(c => ChartSlugs.DifficultySlug(c) == difficulty &&
                            ChartSlugs.SlugifySong(c.Song.Name) == song))
            .FirstOrDefault();
        if (match == null) return null;

        var canonical = await CanonicalPathFor(match.Id, defaultMix, cancellationToken);
        return canonical == null ? null : new ChartUrlResolution(match.Id, canonical, mix);
    }

    public async Task<Chart?> FindInMixOrUrlMix(Guid chartId, MixEnum viewerMix, MixEnum urlMix,
        CancellationToken cancellationToken)
    {
        return await FindInMix(viewerMix, chartId, cancellationToken)
               ?? await FindInMix(urlMix, chartId, cancellationToken);
    }

    public static IEnumerable<Chart> OnePerAddress(IEnumerable<Chart> charts)
    {
        return charts.GroupBy(c => c.PathOnItsMix())
            .Select(sharing => sharing.OrderBy(c => c.CanonicalPath() != sharing.Key).ThenBy(c => c.Id).First());
    }

    private async Task<Chart?> FindInMix(MixEnum mix, Guid chartId, CancellationToken cancellationToken)
    {
        return (await Charts(mix, cancellationToken)).FirstOrDefault(c => c.Id == chartId);
    }

    private async Task<IReadOnlyList<Chart>> Charts(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix(nameof(ChartUrlResolver), mix), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return (IReadOnlyList<Chart>)(await _mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true),
                    cancellationToken))
                .ToArray();
        }))!;
    }
}
