using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.Web.Pages;

public sealed class FrontDoorModel : PageModel
{
    public const MixEnum ShowcaseMix = IUiSettingsAccessor.DefaultMix;
    public const int ShowcaseLevel = 21;

    private const string ShowcaseCacheKey = "FrontDoor_Showcase";

    private readonly IMemoryCache _cache;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly DifficultyGlow _glow;
    private readonly IOptions<DevAuthConfiguration> _devAuth;
    private readonly IMediator _mediator;
    private GlowingCharts _glows = GlowingCharts.None;

    public FrontDoorModel(IMediator mediator, IOptions<DevAuthConfiguration> devAuth, IMemoryCache cache,
        IDateTimeOffsetAccessor clock, DifficultyGlow glow)
    {
        _mediator = mediator;
        _devAuth = devAuth;
        _cache = cache;
        _clock = clock;
        _glow = glow;
    }

    public LedgerActivityStats? Ledger { get; private set; }
    public PlayerbaseCounts Playerbase { get; private set; } = null!;
    public int CommunityCount { get; private set; }

    public int PulseCap { get; private set; }

    public IReadOnlyList<FrontDoorTierBand> TierBands { get; private set; } = Array.Empty<FrontDoorTierBand>();
    public IReadOnlyList<FrontDoorWeeklyRow> WeeklyRows { get; private set; } = Array.Empty<FrontDoorWeeklyRow>();
    public int WeeklyMoreCount { get; private set; }
    public DateTimeOffset? WeeklyExpiration { get; private set; }

    public TimeSpan? WeeklyRotatesIn => WeeklyExpiration is { } exp
        ? exp > _clock.Now ? exp - _clock.Now : TimeSpan.Zero
        : null;

    public string? ReturnUrl { get; private set; }

    public LitBubble? BubbleOf(Chart chart) => ShareCardImages.DifficultyBubble(chart, _glows);

    public string SignInHref(string path)
    {
        return SignInReturnUrl.Append(path, ReturnUrl);
    }

    public static string ScoreBasisShort(long records) => records >= 1_000_000
        ? $"{records / 1_000_000d:0.#}M+"
        : records.ToString("N0");

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        ReturnUrl = SignInReturnUrl.Sanitize(Request.Query[SignInReturnUrl.QueryKey]);
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(ReturnUrl ?? "/");

        if (_devAuth.Value.Enabled &&
            !(await _mediator.Send(new GetChartsQuery(MixEnum.Phoenix), cancellationToken)).Any())
            return Redirect("/Dev/Populate");

        Ledger = await _mediator.Send(new GetLedgerActivityStatsQuery(), cancellationToken);
        Playerbase = await _mediator.Send(new GetPlayerbaseStatsQuery(), cancellationToken);
        CommunityCount = await _mediator.Send(new GetCommunityCountQuery(), cancellationToken);

        if (Ledger != null)
        {
            var counts = Ledger.DailyVolumes.Select(v => v.Count).OrderBy(c => c).ToArray();
            PulseCap = Math.Max(counts[(int)Math.Floor((counts.Length - 1) * 0.9)], 1);
        }

        var showcase = (await _cache.GetOrCreateAsync(ShowcaseCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return await ComposeShowcase(cancellationToken);
        }))!;
        TierBands = showcase.TierBands;
        WeeklyRows = showcase.WeeklyRows;
        WeeklyMoreCount = showcase.WeeklyMoreCount;
        WeeklyExpiration = showcase.WeeklyExpiration;
        _glows = await _glow.EndsShownOn(ShowcaseMix, cancellationToken);

        return Page();
    }

    private async Task<ShowcaseData> ComposeShowcase(CancellationToken cancellationToken)
    {
        var charts = (await _mediator.Send(new GetChartsQuery(ShowcaseMix), cancellationToken))
            .ToDictionary(c => c.Id);

        var ranked = await _mediator.Send(
            new GetBlendedTierListQuery(ChartType.Single, ShowcaseLevel, "Pass", Mix: ShowcaseMix),
            cancellationToken);
        var scoringLevels = await _mediator.Send(new GetChartScoringLevelsQuery(ShowcaseMix), cancellationToken);
        var folder = ranked.Entries.Where(e => charts.ContainsKey(e.ChartId)).ToArray();
        var bands = new[]
            {
                TierListCategory.Easy, TierListCategory.Medium,
                TierListCategory.Hard, TierListCategory.VeryHard
            }
            .Select(category =>
            {
                var inBand = folder.Where(e => e.Category == category)
                    .OrderBy(e => scoringLevels.TryGetValue(e.ChartId, out var level) ? level : 0)
                    .ThenBy(e => e.Order)
                    .Select(e => charts[e.ChartId])
                    .ToArray();
                return new FrontDoorTierBand(category, inBand.Take(2).ToArray(),
                    Math.Max(inBand.Length - 2, 0));
            })
            .Where(b => b.Charts.Count > 0)
            .ToArray();

        var weeklyCharts = (await _mediator.Send(new GetWeeklyChartsQuery(ShowcaseMix), cancellationToken))
            .Where(w => charts.ContainsKey(w.ChartId))
            .ToArray();
        var leaders = (await _mediator.Send(new GetWeeklyChartEntriesQuery(Mix: ShowcaseMix), cancellationToken))
            .Where(e => !e.IsBroken)
            .GroupBy(e => e.ChartId)
            .ToDictionary(g => g.Key, g => g.Max(e => (int)e.Score));
        var rows = weeklyCharts
            .OrderByDescending(w => leaders.ContainsKey(w.ChartId))
            .ThenBy(w => (int)charts[w.ChartId].Level)
            .Take(2)
            .Select(w => new FrontDoorWeeklyRow(charts[w.ChartId],
                leaders.TryGetValue(w.ChartId, out var s) ? s : null))
            .ToArray();

        return new ShowcaseData(bands, rows, Math.Max(weeklyCharts.Length - rows.Length, 0),
            weeklyCharts.Length > 0 ? weeklyCharts.Min(w => w.ExpirationDate) : null);
    }

    private sealed record ShowcaseData(
        IReadOnlyList<FrontDoorTierBand> TierBands,
        IReadOnlyList<FrontDoorWeeklyRow> WeeklyRows,
        int WeeklyMoreCount,
        DateTimeOffset? WeeklyExpiration);
}

public sealed record FrontDoorTierBand(TierListCategory Category, IReadOnlyList<Chart> Charts, int MoreCount);

public sealed record FrontDoorWeeklyRow(Chart Chart, int? LeaderScore);
