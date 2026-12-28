using System.Diagnostics.CodeAnalysis;
using MediatR;
using Microsoft.JSInterop;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Theming;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Web.Services;

[ExcludeFromCodeCoverage]
public sealed record PumbilityShareTile(Chart Chart, PhoenixScore? Score, PhoenixPlate? Plate, bool Broken,
    bool IsToDo, bool Carried, double? Gain, PhoenixScore? Expected, double? PoolValue);

[ExcludeFromCodeCoverage]
public sealed record PumbilityShareSection(string Name, TierListCategory? Tier, IReadOnlyList<PumbilityShareTile> Tiles,
    RarityBand? Band = null);

public sealed class PumbilityShareCard
{
    private readonly IMediator _mediator;
    private readonly IJSRuntime _js;
    private readonly DifficultyGlow _glow;
    private readonly Func<string, string> _localize;
    private readonly Guid _userId;

    private readonly Dictionary<ChartType, IReadOnlySet<Guid>> _top50ByType = new();
    private IReadOnlySet<Guid>? _top50Combined;

    public PumbilityShareCard(IMediator mediator, IJSRuntime js, DifficultyGlow glow, Guid userId, Func<string, string> localize)
    {
        _mediator = mediator;
        _js = js;
        _glow = glow;
        _userId = userId;
        _localize = localize;
    }

    public void Forget()
    {
        _top50ByType.Clear();
        _top50Combined = null;
    }

    public async Task<IReadOnlyList<TierListShareCard.Row>> ComposeRows(IReadOnlyList<PumbilityShareSection> sections,
        ShareCardOptions options, MixEnum mix,
        IReadOnlyDictionary<Guid, IReadOnlyList<TierListChartCard.CardSkillChip>> skills,
        CancellationToken cancellationToken)
    {
        await EnsureMemberships(options, sections, mix, cancellationToken);
        var glows = await _glow.EndsShownOn(mix, cancellationToken);
        var palette = MixThemes.PaletteFor(mix);
        return sections
            .Where(s => s.Tiles.Count > 0)
            .Select(s => new TierListShareCard.Row(s.Name,
                s.Tier is { } tier ? MixThemes.PumbilityHex(mix, tier)
                : s.Band is { } band ? MixThemes.RarityHex(mix, band)
                : palette.Primary,
                s.Tiles.Select(t => ShareCardComposer.Compose(Facts(t, options, mix, skills, glows), options, mix, palette))
                    .ToArray()))
            .ToArray();
    }

    public TierListShareCard Card(ShareCardTitles.Header header, string url, IReadOnlyList<TierListShareCard.Row> rows,
        ShareCardOptions options, MixEnum mix)
    {
        var palette = MixThemes.PaletteFor(mix);
        return new TierListShareCard(
            header.Title,
            header.Subtitle,
            header.Stamp ?? string.Empty,
            palette.Primary, palette.Background, palette.Surface, palette.Ink, palette.InkMuted,
            url,
            null,
            rows,
            ShareCardComposer.Legend(options, mix, palette, _localize));
    }

    public async Task<TierListShareCard?> Sample(IReadOnlyList<Chart> charts, ShareCardOptions options, MixEnum mix,
        IReadOnlyDictionary<Guid, IReadOnlyList<TierListChartCard.CardSkillChip>> skills,
        ShareCardTitles.Header header, string url)
    {
        var picked = charts.Take(ShareCardSample.Size).ToArray();
        if (picked.Length == 0) return null;
        var palette = MixThemes.PaletteFor(mix);
        var glows = await _glow.EndsShownOn(mix);
        var facts = ShareCardSample.Facts(picked, mix,
            c => options.Skills && skills.TryGetValue(c.Id, out var chips) ? chips : null,
            c => ShareCardImages.DifficultyBubble(c, glows));
        var rows = new[]
        {
            new TierListShareCard.Row(_localize("Example"), palette.Primary,
                facts.Select(f => ShareCardComposer.Compose(f, options, mix, palette)).ToArray())
        };
        return Card(header, url, rows, options, mix);
    }

    public async Task Download(TierListShareCard card, ShareCardDownloadRequest request, string fileName)
    {
        var urls = ShareCardArt.CollectUrls(card);
        var done = 0;
        request.Progress(new ShareCardFetchProgress(0, urls.Count, false));
        foreach (var batch in urls.Chunk(ShareCardArt.FetchBatch))
        {
            await _mediator.Send(new PrefetchShareCardArtCommand(batch), request.Token);
            done += batch.Length;
            request.Progress(new ShareCardFetchProgress(done, urls.Count, false));
        }

        request.Progress(new ShareCardFetchProgress(urls.Count, urls.Count, true));
        var bytes = await _mediator.Send(new GetTierListShareCardQuery(card), request.Token);
        using var stream = new MemoryStream(bytes);
        using var streamRef = new DotNetStreamReference(stream);
        var module = await _js.InvokeAsync<IJSObjectReference>("import", "./js/helpers.js");
        await module.InvokeVoidAsync("downloadFileFromStream", fileName, streamRef);
    }

    private async Task EnsureMemberships(ShareCardOptions options, IReadOnlyList<PumbilityShareSection> sections,
        MixEnum mix, CancellationToken cancellationToken)
    {
        if (!options.BoundaryTop50) return;
        _top50Combined ??= (await _mediator.Send(new GetTop50ForPlayerQuery(_userId, null, 50, mix), cancellationToken))
            .Select(s => s.ChartId).ToHashSet();
        foreach (var type in sections.SelectMany(s => s.Tiles).Select(t => t.Chart.Type).Distinct())
            if (!_top50ByType.ContainsKey(type))
                _top50ByType[type] = (await _mediator.Send(new GetTop50ForPlayerQuery(_userId, type, 50, mix), cancellationToken))
                    .Select(s => s.ChartId).ToHashSet();
    }

    private ShareCardComposer.TileFacts Facts(PumbilityShareTile tile, ShareCardOptions options, MixEnum mix,
        IReadOnlyDictionary<Guid, IReadOnlyList<TierListChartCard.CardSkillChip>> skills, GlowingCharts glows)
    {
        var current = options.Pumbility && !options.ExpectedGains
            ? tile.PoolValue ?? ShareCardComposer.CurrentPumbility(tile.Chart, tile.Score, tile.Plate, tile.Broken, mix)
            : null;
        return new ShareCardComposer.TileFacts(tile.Chart, tile.Score, tile.Plate,
            Passed: tile.Score != null && !tile.Broken,
            Broken: tile.Broken,
            IsToDo: tile.IsToDo,
            PassedInOtherMix: tile.Carried,
            InTop50Type: _top50ByType.TryGetValue(tile.Chart.Type, out var typed) && typed.Contains(tile.Chart.Id),
            InTop50Combined: _top50Combined?.Contains(tile.Chart.Id) ?? false,
            tile.Gain, tile.Expected, current,
            options.Skills && skills.TryGetValue(tile.Chart.Id, out var chips) ? chips : null,
            ShareCardImages.DifficultyBubble(tile.Chart, glows));
    }
}
