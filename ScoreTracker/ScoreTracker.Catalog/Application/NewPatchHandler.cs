using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class NewPatchHandler(PatchDesk desk, IOfficialChannelClient youTube, IPatchRepository patches, IChartRepository charts) : IRequestHandler<GetNewPatchQuery, NewPatchRecord>, IRequestHandler<GetChartsUpkeepQuery, ChartsUpkeepRecord>
{
    private const MixEnum Mix = MixEnum.Phoenix2;

    public async Task<NewPatchRecord> Handle(GetNewPatchQuery request, CancellationToken cancellationToken)
    {
        var (catalog, kept, now) = (await charts.GetCatalog(cancellationToken), await patches.GetAll(cancellationToken), desk.Now);
        var (last, newest, there) = (LastVersionIn(catalog), kept.FirstOrDefault(), new OnPhoenix2(catalog));
        return new NewPatchRecord(last == null ? null : InBrief(catalog, last), youTube.HasKey, now.Gathering,
            newest == null || last != null && PatchNumber.Of(newest.Version) < PatchNumber.Of(last.Version) ? null : new PatchPlanRecord(newest.Version, newest.Day, newest.Songs.Select(song => song.Song with { IsAdded = there.Has(song) }).ToArray(), newest.Loose))
        {
            Found = Out(now.Found, last),
            Waiting = kept.SelectMany(patch => patch.Songs.Where(song => !there.Has(song) && (song.State == KeptState.Waits || patch != newest)).Select(song => new WaitingSongRecord(patch.Version, song.Song, PatchQuestions.Of(song.Song)))).ToArray()
        };
    }

    public async Task<ChartsUpkeepRecord> Handle(GetChartsUpkeepQuery request, CancellationToken cancellationToken)
    {
        var (catalog, upkeep, now) = (await charts.GetCatalog(cancellationToken), await patches.GetUpkeep(ExternalAliasSources.PiuCenter, cancellationToken), desk.Now);
        var (there, comesIn) = (new OnPhoenix2(catalog), now.Gathering is { IsOver: false } running ? running.Version : null);
        return new ChartsUpkeepRecord(upkeep.NamesWithoutAChart, Out(now.Found, LastVersionIn(catalog)),
            upkeep.Left.Where(left => left.Version != comesIn && !there.Has(left.Song)).GroupBy(left => left.Version).OrderByDescending(patch => PatchNumber.Of(patch.Key)).Select(patch => (patch.Key, patch.Count())).ToArray());
    }

    private static PatchFoundRecord? Out(PatchFoundRecord? found, VersionStamp? last) => found != null && last != null && PatchNumber.Of(found.Version) <= PatchNumber.Of(last.Version) ? null : found;

    public static VersionStamp? LastVersionIn(ChartCatalog catalog) => catalog.VersionsOf(Mix).Where(version => PatchNumber.Of(version.Version) != null).MaxBy(version => PatchNumber.Of(version.Version));

    private static PatchInBrief InBrief(ChartCatalog catalog, VersionStamp last)
    {
        var added = catalog.In(Mix).Values.Where(chart => chart is { IsGhost: false, AddedIn: { } version } && PatchNumber.Of(version.Version) == PatchNumber.Of(last.Version)).ToArray();
        return new PatchInBrief(last.Version.TrimStart('v'), last.ReleaseDate, added.Select(chart => chart.Song.Name).Distinct().Count(), added.Length);
    }
}
