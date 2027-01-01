using MediatR;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Controllers;

/// <summary>
///     The /Charts CSV export — a UI-support endpoint (culture/sitemap family, not under
///     api/*): it accepts the page's own query-string filters plus a column list,
///     runs the unpaged search, and streams the file. My* columns require the signed-in
///     caller; anonymous requests get them silently dropped.
/// </summary>
public class ChartsExportController : Controller
{
    private readonly ChartListAddressReader _addresses;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly FeatureGate _features;
    private readonly IMediator _mediator;
    private readonly IUiSettingsAccessor _uiSettings;

    public ChartsExportController(IMediator mediator, ICurrentUserAccessor currentUser,
        IUiSettingsAccessor uiSettings, ChartListAddressReader addresses, FeatureGate features)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _uiSettings = uiSettings;
        _addresses = addresses;
        _features = features;
    }

    [HttpGet("Charts/Export.csv")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var mix = Enum.TryParse<MixEnum>(Request.Query["Mix"], true, out var explicitMix)
            ? explicitMix
            : await MixWithoutTheParameter(cancellationToken);
        var userId = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var address = _features.IsOn(FeatureToggle.EveryMix)
            ? (await _addresses.Read(Request.Query, mix, cancellationToken)).For(userId != null)
            : null;
        var mixes = address?.LookingAt(mix) ?? [mix];

        var requested = Request.Query["Columns"].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var wanted = requested.Length == 0 ? ChartExport.DefaultColumns : requested;
        var columns = ChartExport.ColumnsFor(mixes)
            .Where(c => wanted.Contains(c.Key, StringComparer.OrdinalIgnoreCase))
            .Where(c => !c.RequiresUser || userId != null)
            .ToArray();
        var bundles = ChartExport.Bundles
            .Where(b => wanted.Contains(b.Key, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        IReadOnlyList<string> metricNames = Array.Empty<string>();
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal>>? metrics = null;
        if (bundles.Length > 0)
        {
            var catalog = ChartExport.ExportableMetricNames(
                await _mediator.Send(new GetChartMetricNamesQuery(), cancellationToken));
            metricNames = bundles.SelectMany(b => b.Expand(catalog)).Distinct(StringComparer.Ordinal).ToArray();
            metrics = await _mediator.Send(new GetChartMetricsQuery(), cancellationToken);
        }

        if (columns.Length == 0 && metricNames.Count == 0)
            return BadRequest("No exportable columns requested.");


        var charts = await Charts(address, mix, userId, columns.Any(c => c.CountsScores), cancellationToken);
        var playCounts = columns.Any(c => c.Scope == ChartExport.Scope.Phoenix2Only) && userId != null
            ? await _mediator.Send(new GetPlayerChartPlayCountsQuery(userId.Value, MixEnum.Phoenix2), cancellationToken)
            : null;
        var context = new ChartExport.ExportContext($"{Request.Scheme}://{Request.Host}", playCounts, metrics);
        var csv = ChartExport.Write(charts, columns, context, metricNames);

        return File(CsvText.ToBytes(csv), CsvText.ContentType, ChartListMixes.NameOfTheFile(mixes));
    }

    private async Task<IReadOnlyList<ChartSearchResult>> Charts(ChartListAddress? address, MixEnum mix, Guid? userId,
        bool withCounts, CancellationToken cancellationToken)
    {
        if (address == null)
            return (await _mediator.Send(ChartSearchUrlParser.Parse(Request.Query, mix, userId) with
                { IncludeScoreCounts = withCounts }, cancellationToken)).Results;

        return (await _mediator.Send(new GetChartListQuery(address.LookingAt(mix), userId)
        {
            Text = address.Text, Filter = address.Filter, Sort = address.SortInUse, IsTurnedRound = address.IsTurnedRound,
            Page = null, IncludeScoreCounts = withCounts
        }, cancellationToken)).Charts;
    }

    private async Task<MixEnum> MixWithoutTheParameter(CancellationToken cancellationToken)
    {
        var saved = _currentUser.IsLoggedIn
            ? await _uiSettings.GetSetting(IUiSettingsAccessor.MixSettingKey, cancellationToken)
            : null;
        return Enum.TryParse<MixEnum>(saved, out var mix) ? mix : MixEnum.Phoenix;
    }
}
