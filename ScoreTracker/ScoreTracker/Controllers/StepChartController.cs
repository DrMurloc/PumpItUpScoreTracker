using MediatR;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Controllers;

/// <summary>
///     The step-chart JSON pair — UI-support endpoints (the /Charts/Export.csv family, never
///     api/*), one per cache life (docs/design/step-chart-failure-map.md D13):
///     <list type="bullet">
///         <item>
///             the <b>payload</b> changes only at ingest, so it answers with an ETag built
///             from the vintage and revalidates for free between uploads;
///         </item>
///         <item>
///             the <b>pins</b> move with every import and carry the viewer's own runs, so they
///             cache privately and briefly. Pins are placed and clustered HERE — the client
///             draws times, it never touches a judgement count (D10/D11).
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
        if (record is not { Visibility: StepChartVisibility.Full } || record.NoteCount is not > 0)
            return Json(Empty());

        var viewerId = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var result = await _mediator.Send(new GetChartStageBreaksQuery(chartId, parsedMix, viewerId),
            cancellationToken);
        var breaks = result.Breaks;
        if (breaks.Count == 0 && result.Unplaced == 0 && result.FinishedFails == 0) return Json(Empty());

        var events = record.Rows.Select(r => r.Time)
            .Concat(record.TickTimes)
            .OrderBy(t => t)
            .ToArray();

        var life = new List<decimal>();
        var walk = new List<decimal>();
        var pass = new List<(decimal Time, string? Plate, string? Grade)>();
        var yours = new List<decimal>();
        foreach (var row in breaks)
        {
            var walkedOff = row.IsWalkOff;
            var judged = walkedOff
                ? Math.Max(1, row.Judged - StageBreakCauseSolver.WalkOffMissFloor)
                : row.Judged;
            var time = BreakPositionSolver.Place(judged, events, record.NoteCount.Value);
            if (time == null) continue;
            if (row.IsNonLifebarBreak) pass.Add((time.Value, row.PassPlate, row.PassGrade));
            else if (walkedOff) walk.Add(time.Value);
            else life.Add(time.Value);
            if (row.IsViewer) yours.Add(time.Value);
        }

        var pins = BreakPositionSolver.Cluster(life)
            .Select(c => new
            {
                t = c.Time, n = c.Count, from = c.From, to = c.To, cause = "life",
                cmds = Array.Empty<string>()
            })
            .Concat(BreakPositionSolver.Cluster(walk)
                .Select(c => new
                {
                    t = c.Time, n = c.Count, from = c.From, to = c.To, cause = "walk",
                    cmds = Array.Empty<string>()
                }))
            .Concat(BreakPositionSolver.Cluster(pass.Select(p => p.Time))
                .Select(c => new
                {
                    t = c.Time, n = c.Count, from = c.From, to = c.To, cause = "pass",
                    cmds = pass.Where(p => p.Time >= c.From && p.Time <= c.To)
                        .SelectMany(p => CommandArt(p.Plate, p.Grade))
                        .Distinct()
                        .Take(3)
                        .ToArray()
                }))
            .OrderBy(p => p.t)
            .ToArray();

        return Json(new
        {
            total = life.Count + walk.Count + pass.Count,
            life = life.Count,
            walk = walk.Count,
            pass = pass.Count,
            unplaced = result.Unplaced,
            finished = result.FinishedFails,
            yours = yours.OrderBy(t => t).ToArray(),
            pins
        });
    }

    /// <summary>
    ///     The command-window art stems for a break's named targets, both when both were named
    ///     (D31). Stored as full names; the art files are keyed the way the badge keys them —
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
