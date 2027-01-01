using System.Globalization;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetStepArtistHandler(ArtistReader artists, IChartRepository charts, ChartFactReader facts, ChartNameReader names, CatalogMemory memory, IMemoryCache cache)
    : IRequestHandler<GetStepArtistQuery, ArtistAtAnAddress<StepArtistPage>>
{
    private const int MostTiles = 16;

    public async Task<ArtistAtAnAddress<StepArtistPage>> Handle(GetStepArtistQuery request, CancellationToken cancellationToken)
    {
        var (index, person) = await artists.Find(request, Listed.StepArtists, cancellationToken);
        if (person is not { Page: { } address }) return new ArtistAtAnAddress<StepArtistPage>(null, person?.LeadsTo);

        var looked = await artists.Look(request, person.Charts, chart => [chart], cancellationToken);
        var shown = looked.Shown.Select(chart => chart.ReadOn(looked.Way == WayToLook.All ? [] : looked.Mixes)).ToArray();
        var tiles = await MostPlayed(shown, person, cancellationToken);
        var bests = request.UserId is { } userId
            ? new PlayerBests(await facts.GetBests(tiles.Select(chart => chart.Mix).Distinct().ToArray(), userId, cancellationToken))
            : PlayerBests.OfNobody;
        var catalog = await charts.GetCatalog(cancellationToken);
        var page = new StepArtistPage(person.Name, address, index.Known, person.Charts.Select(chart => chart.ReadOn([]))
            .OrderBy(chart => chart.Type == ChartType.CoOp).ThenBy(chart => chart.Mix.HasTheOldScale()).ThenByDescending(chart => (int)chart.Level).First())
        {
            Ways = looked.Ways, Way = looked.Way,
            WithOthers = person.Charts.Count(chart => index.SteppersOf(chart).Count > 1),
            OnlySongOfTheName = index.SongArtists.Called(person.Name) is { Page: null } made ? made.Songs[0].Song : null,
            Skills = await Skills(person, catalog, cancellationToken),
            Levels = GetPeopleListHandler.ByLevel(shown),
            MostPlayed = tiles.Select(chart => new ChartOfASong(chart, catalog.Find(chart.Id)!.On.Where(on => !on.IsGhost).Select(bests.OnAMix).ToArray())).ToArray()
        };
        return new ArtistAtAnAddress<StepArtistPage>(await artists.About(page, request, Listed.StepArtists, person, tiles, cancellationToken));
    }

    private async Task<Chart[]> MostPlayed(IReadOnlyList<Chart> shown, Person person, CancellationToken cancellationToken)
    {
        var players = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, int>>();
        foreach (var mix in shown.Select(chart => chart.Mix).Distinct()) players[mix] = await PlayersOn(mix, person, cancellationToken);
        var places = await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken);
        return shown.OrderByDescending(chart => players[chart.Mix].GetValueOrDefault(chart.Id)).ThenBy(chart => places[chart.Song.Name]).ThenBy(chart => chart.Type).ThenBy(chart => (int)chart.Level)
            .Take(MostTiles).ToArray();
    }

    private async Task<IReadOnlyDictionary<Guid, int>> PlayersOn(MixEnum mix, Person person, CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring()) return new Dictionary<Guid, int>();
        var key = CacheKeys.Mix("ChartsOfAStepArtist", mix, person.Path);
        if (cache.TryGetValue(key, out IReadOnlyDictionary<Guid, int>? kept)) return kept!;

        var theirs = person.Charts.Where(chart => chart.In(mix) != null).Select(chart => chart.Id).ToArray();
        var players = (await facts.CountScores(mix, theirs, cancellationToken)).ToDictionary(chart => chart.Key, chart => chart.Value.Count);
        cache.Set(key, (IReadOnlyDictionary<Guid, int>)players, facts.UntilNextRecount());
        return players;
    }

    private async Task<IReadOnlyList<SkillOfAnArtist>> Skills(Person person, ChartCatalog catalog, CancellationToken cancellationToken)
    {
        var steps = await facts.GetSteps(cancellationToken);
        var everybodys = await memory.Get(catalog, "Songs__SkillsOfEverybody", () => Task.FromResult(SkillShares.Of(catalog.Charts.Where(chart => chart.On.Any(on => !on.IsGhost)).Select(chart => steps(chart.Id).Picks))));
        return SkillShares.Of(person.Charts.Select(chart => steps(chart.Id).Picks)).Beside(everybodys);
    }
}
