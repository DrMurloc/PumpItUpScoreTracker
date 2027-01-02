using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetStepChartsHandler(StepChartDesk desk, IGitHubClient gitHub, IChartRepository charts, IChartStepChartRepository stepCharts, IStepChartReleaseRepository releases) : IRequestHandler<GetStepChartsQuery, StepChartsRecord>
{
    public async Task<StepChartsRecord> Handle(GetStepChartsQuery request, CancellationToken cancellationToken)
    {
        var (found, look, work) = desk.Now;
        return new StepChartsRecord(await InBrief(work is { IsLoaded: true } ? work.Files.Version : null, cancellationToken), gitHub.HasToken) { Found = found, Look = look, Work = work, Refused = new ReleasesMet(await releases.GetAll(cancellationToken)).Refused };
    }

    private async Task<StepChartsInBrief?> InBrief(string? workedOut, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        if ((workedOut ?? NewPatchHandler.LastVersionIn(catalog)?.Version.TrimStart('v')) is not { } version) return null;
        var added = catalog.In(MixEnum.Phoenix2).Values.Where(chart => chart is { IsGhost: false, AddedIn: { } since } && PatchNumber.Of(since.Version) == PatchNumber.Of(version)).ToArray();
        var withOne = await stepCharts.GetChartsWithOne(added.Select(chart => chart.Id).ToArray(), cancellationToken);
        var there = added.Where(chart => withOne.Contains(chart.Id)).ToArray();
        return new StepChartsInBrief(version, there.Select(chart => chart.Song.Name).Distinct().Count(), there.Length, added.Length - there.Length);
    }
}
