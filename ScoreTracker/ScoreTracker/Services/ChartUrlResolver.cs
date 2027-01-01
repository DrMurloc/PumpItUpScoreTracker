using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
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

    private readonly IMediator _mediator;

    public ChartUrlResolver(IMediator mediator)
    {
        _mediator = mediator;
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

    public async Task<string?> CanonicalPathFor(Guid chartId, CancellationToken cancellationToken)
    {
        return (await FindChart(chartId, DefaultMix, cancellationToken))?.CanonicalPath();
    }

    public async Task<ChartUrlResolution?> ResolveHistorical(string mixSlug, string songSlug,
        string difficultySlug, CancellationToken cancellationToken)
    {
        if (!MixesBySlug.TryGetValue(mixSlug.ToLowerInvariant(), out var mix)) return null;
        var song = songSlug.ToLowerInvariant();
        var difficulty = difficultySlug.ToLowerInvariant();
        var match = OnePerAddress((await Charts(mix, cancellationToken))
                .Where(c => ChartSlugs.DifficultySlug(c) == difficulty &&
                            ChartSlugs.SlugifySong(c.Song.Name) == song))
            .FirstOrDefault();
        return match == null ? null : new ChartUrlResolution(match.Id, match.CanonicalPath(), mix);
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

    private Task<IEnumerable<Chart>> Charts(MixEnum mix, CancellationToken cancellationToken)
    {
        return _mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true), cancellationToken);
    }
}
