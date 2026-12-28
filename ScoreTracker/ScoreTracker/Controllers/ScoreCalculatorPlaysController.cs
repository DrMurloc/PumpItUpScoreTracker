using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.ScoreCalculator;

namespace ScoreTracker.Web.Controllers;

/// <summary>
///     The score calculator's "load one of your plays" feed — a signed-in UI-support endpoint
///     (the /Charts/Export.csv family, not api/*), so the static page can fill its dialog
///     without running a circuit (PSCALC-012, PSCALC-020). Rows are the
///     caller's own judgement-carrying journal entries, display-ready: the chart's name,
///     bubble and jacket ride along so the script renders without a second call.
/// </summary>
[Authorize]
public class ScoreCalculatorPlaysController : Controller
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly DifficultyGlow _glow;
    private readonly IMediator _mediator;
    private readonly IStringLocalizer<App> _texts;

    public ScoreCalculatorPlaysController(IMediator mediator, ICurrentUserAccessor currentUser, DifficultyGlow glow, IStringLocalizer<App> texts)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _glow = glow;
        _texts = texts;
    }

    [HttpGet("PhoenixCalculator/MyPlays")]
    public async Task<IActionResult> MyPlays([FromQuery] string? mix, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MixEnum>(mix, true, out var parsed) ||
            !ScoreCalculatorMixes.All.Contains(parsed))
            return BadRequest();

        var plays = await _mediator.Send(
            new GetJudgedPlaysQuery(_currentUser.User.Id, parsed), cancellationToken);
        var charts = (await _mediator.Send(new GetChartsQuery(parsed), cancellationToken))
            .ToDictionary(c => c.Id);
        var glows = await _glow.EndsShownOn(parsed, cancellationToken);

        return Json(plays
            .Where(play => play.Judgements != null && charts.ContainsKey(play.ChartId))
            .Select(play =>
            {
                var chart = charts[play.ChartId];
                var bubble = ShareCardImages.DifficultyBubble(chart, glows);
                return new
                {
                    song = chart.Song.Name.ToString(),
                    type = chart.Type.ToString(),
                    difficulty = chart.DifficultyString,
                    bubble = bubble?.Address,
                    glow = bubble is { Hex: not null } ? bubble.Glow.ToString().ToLowerInvariant() : null,
                    why = bubble?.Glow.Reason(_texts),
                    jacket = chart.Song.ImagePath.ToString(),
                    perfects = play.Judgements!.Perfects,
                    greats = play.Judgements.Greats,
                    goods = play.Judgements.Goods,
                    bads = play.Judgements.Bads,
                    misses = play.Judgements.Misses,
                    combo = play.Judgements.MaxCombo ?? 0,
                    isBroken = play.IsBroken
                };
            }));
    }
}
