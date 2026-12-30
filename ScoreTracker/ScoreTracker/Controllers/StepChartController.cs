using MediatR;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers;

/// <summary>
///     The step-chart JSON pair — UI-support endpoints (the /Charts/Export.csv family, never
///     api/*), one per cache life (STEPS-018, STEPS-019):
///     <list type="bullet">
///         <item>
///             the <b>payload</b> changes only at ingest, so it answers with an ETag built
///             from the vintage and revalidates for free between uploads;
///         </item>
///         <item>
///             the <b>pins</b> move with every import and carry the viewer's own runs, so they
///             cache privately and briefly. Pins are placed and clustered on the server — the client
///             draws times, it never touches a judgement count (STEPS-015).
///         </item>
///     </list>
/// </summary>
public class StepChartController : Controller
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;

    public StepChartController(IMediator mediator, ICurrentUserAccessor currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet("Charts/StepChart/{chartId:guid}")]
    public async Task<IActionResult> Payload(Guid chartId, string? mix, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MixEnum>(mix, true, out var parsedMix)) return NotFound();
        var record = await _mediator.Send(new GetChartStepChartQuery(chartId, parsedMix), cancellationToken);
        if (record == null) return NotFound();

        var etag = $"\"sc2-{record.Vintage}-{record.BankedAt.UtcTicks}-{chartId:N}-{parsedMix}\"";
        Response.Headers.CacheControl = "public, max-age=3600, must-revalidate";
        Response.Headers.ETag = etag;
        if (Request.Headers.IfNoneMatch.Contains(etag)) return StatusCode(StatusCodes.Status304NotModified);

        return Json(new
        {
            vintage = record.Vintage,
            panels = record.Panels,
            aligned = record.BeatsAligned,
            visibility = record.Visibility.ToString(),
            noteCount = record.NoteCount,
            implied = record.ImpliedTotal,
            meter = record.Meter,
            rows = record.Rows.Select(r => new object?[] { r.Time, r.PanelMask, r.LeftFootMask, r.Quant, r.Beat }),
            holds = record.Holds.Select(h => new object[] { h.Panel, h.Start, h.End, h.IsLeftFoot ? 1 : 0 }),
            segments = record.Segments.Select(s => new object?[]
            {
                s.Start, s.End, s.Enps, s.Level,
                (s.Badges ?? Array.Empty<string>()).Select(BadgeLabels.DisplayName),
                s.Pace
            }),
            ranges = record.RangesOfInterest.Select(r => new object[] { r.Start, r.End })
        });
    }

    [HttpGet("Charts/StepChart/{chartId:guid}/Breaks")]
    public async Task<IActionResult> Breaks(Guid chartId, string? mix, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MixEnum>(mix, true, out var parsedMix)) return NotFound();
        Response.Headers.CacheControl = "private, max-age=300";

        var record = await _mediator.Send(new GetChartStepChartQuery(chartId, parsedMix), cancellationToken);
        if (record is not { HasMarkers: true }) return Json(Empty());

        var viewerId = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var result = await _mediator.Send(new GetChartStageBreaksQuery(chartId, parsedMix, viewerId),
            cancellationToken);
        if (result.Breaks.Count == 0 && result.Unplaced == 0 && result.FinishedFails == 0) return Json(Empty());

        var runs = EndedRuns.Place(record, result.Breaks);
        var pins = Pins(runs, RunEnding.Life, "life")
            .Concat(Pins(runs, RunEnding.WalkOff, "walk"))
            .Concat(Pins(runs, RunEnding.StagePass, "pass"))
            .OrderBy(p => p.t)
            .ToArray();

        return Json(new
        {
            total = runs.Count,
            life = runs.Count(r => r.Ending == RunEnding.Life),
            walk = runs.Count(r => r.Ending == RunEnding.WalkOff),
            pass = runs.Count(r => r.Ending == RunEnding.StagePass),
            unplaced = result.Unplaced,
            finished = result.FinishedFails,
            yours = runs.Where(r => r.IsViewer).Select(r => r.Time).OrderBy(t => t).ToArray(),
            pins
        });
    }

    private static IEnumerable<Pin> Pins(IReadOnlyList<EndedRun> runs, RunEnding ending, string cause)
    {
        var ended = runs.Where(r => r.Ending == ending).ToArray();
        return BreakPositionSolver.Cluster(ended.Select(r => r.Time))
            .Select(c => new Pin(c.Time, c.Count, c.From, c.To, cause,
                ending != RunEnding.StagePass
                    ? Array.Empty<string>()
                    : ended.Where(r => r.Time >= c.From && r.Time <= c.To)
                        .SelectMany(r => CommandArt(r.PassPlate, r.PassGrade))
                        .Distinct()
                        .Take(3)
                        .ToArray()));
    }

    private sealed record Pin(decimal t, int n, decimal from, decimal to, string cause, string[] cmds);

    /// <summary>
    ///     The command-window art stems for a break's named targets, both when both were named
    ///     (STEPS-017, STEPS-019). Stored as full names; the art files are keyed the way the badge keys them —
    ///     plate shorthand, grade name.
    /// </summary>
    private static IEnumerable<string> CommandArt(string? plate, string? grade)
    {
        var parsedPlate = PhoenixPlateHelperMethods.TryParse(plate);
        if (parsedPlate != null) yield return $"Pass_Plate_{parsedPlate.Value.GetShorthand()}";
        var parsedGrade = PhoenixLetterGradeHelperMethods.TryParse(grade);
        if (parsedGrade != null) yield return $"Pass_Grade_{parsedGrade.Value.GetName()}";
    }

    private static object Empty()
    {
        return new
        {
            total = 0, life = 0, walk = 0, pass = 0, unplaced = 0, finished = 0,
            yours = Array.Empty<decimal>(), pins = Array.Empty<object>()
        };
    }
}
