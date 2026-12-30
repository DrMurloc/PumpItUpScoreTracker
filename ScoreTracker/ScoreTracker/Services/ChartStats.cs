using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Services;

public sealed record ChartFindings(IReadOnlyList<ChartHistoryEvent> Life, PopulationVerdict? Population);

public sealed record AlikeChart(Chart Chart, ChartSimilarityRecord Match, ChartIntensityFacts? Intensity)
{
    public RecordedPhoenixScore? Best { get; init; }

    public PeerStanding? Standing { get; init; }
}

public sealed class ChartStats(IMediator mediator, ICurrentUserAccessor currentUser, IStringLocalizer<App> localizer)
{
    private Guid? Viewer => currentUser.IsLoggedIn ? currentUser.User.Id : null;

    public static double? NotesPerSecond(Chart chart)
    {
        return chart is { NoteCount: > 0 and var notes, Song.Duration.TotalSeconds: > 0 and var seconds } ? notes / seconds : null;
    }

    public async Task<ChartFindings> Findings(Chart chart, MixEnum mix)
    {
        var facets = await mediator.Send(new GetChartVerdictQuery(chart.Id, mix));
        return new ChartFindings(ChartLifeEvents.Of(chart, facets.OfType<HistoryVerdict>().FirstOrDefault()),
            facets.OfType<PopulationVerdict>().FirstOrDefault());
    }

    public async Task<IReadOnlyList<Skill>> Skills(Chart chart, MixEnum mix)
    {
        var identityRead = mediator.Send(new GetChartIdentityQuery([chart.Id], mix));
        var speeds = await mediator.Send(new GetTierListWithFallbackQuery(SpeedBandLabels.ListName, mix));
        var band = speeds.IsProvisionalFallback ? null : speeds.Entries.FirstOrDefault(entry => entry.ChartId == chart.Id)?.Category;
        return IdentityChips.ToSkills((await identityRead).GetValueOrDefault(chart.Id), band, localizer);
    }

    public Task<ChartPumbilityPresenceRecord?> Presence(Chart chart, MixEnum mix)
    {
        return mediator.Send(new GetChartPumbilityPresenceQuery(chart.Id, mix, Viewer));
    }

    public Task<ChartStepAnalysisRecord?> Analysis(Chart chart)
    {
        return mediator.Send(new GetChartStepAnalysisQuery(chart.Id));
    }

    public async Task<IReadOnlyList<AlikeChart>> Alike(Chart chart, MixEnum mix)
    {
        if (mix.UsesLegacyScoring()) return [];

        var matches = (await mediator.Send(new GetSimilarChartsQuery(chart.Id, mix)))
            .Where(match => match.Score >= ChartSimilarityRecord.MatchFloor).ToArray();
        if (matches.Length == 0) return [];

        var charts = (await mediator.Send(new GetChartsQuery(mix, ChartIds: matches.Select(match => match.ChartId).ToArray()))).ToDictionary(each => each.Id);
        if (charts.Count == 0) return [];

        var analysesRead = mediator.Send(new GetChartStepAnalysesQuery(charts.Keys.ToArray()));
        var (bestsRead, standingsRead) = Viewer is { } me
            ? (mediator.Send(new GetPhoenixRecordsQuery(me, mix, true)), mediator.Send(new GetPeerStandingsQuery(mix, charts.Keys)))
            : (Task.FromResult(Enumerable.Empty<RecordedPhoenixScore>()), Task.FromResult<IReadOnlyDictionary<Guid, PeerStanding>>(new Dictionary<Guid, PeerStanding>()));
        await Task.WhenAll(analysesRead, bestsRead, standingsRead);

        var (analyses, standings) = (await analysesRead, await standingsRead);
        var bests = (await bestsRead).Where(best => charts.ContainsKey(best.ChartId)).ToDictionary(best => best.ChartId);
        return matches.Where(match => charts.ContainsKey(match.ChartId))
            .Select(match => (Chart: charts[match.ChartId], Match: match))
            .Select(each => new AlikeChart(each.Chart, each.Match, ChartIntensityFacts.For(each.Chart, analyses.GetValueOrDefault(each.Chart.Id)))
            {
                Best = bests.GetValueOrDefault(each.Chart.Id), Standing = standings.GetValueOrDefault(each.Chart.Id)
            }).ToArray();
    }
}
