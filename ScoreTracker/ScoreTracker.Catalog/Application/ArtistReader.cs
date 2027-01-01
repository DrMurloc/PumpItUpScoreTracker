using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class ArtistReader(SongReader songs, ListFinder finder, PqlFactReader facts)
{
    public async Task<(SongIndex Index, Person? Person)> Find(ArtistQuestion asked, Listed of, CancellationToken cancellationToken)
    {
        var (_, index) = await songs.Read(cancellationToken);
        return (index, index.Of(of).At(asked.Address));
    }

    public async Task<LookedAt<T>> Look<T>(ArtistQuestion asked, IReadOnlyList<T> made, Func<T, IReadOnlyList<ChartLineage>> chartsOf, CancellationToken cancellationToken)
    {
        var mixes = (asked.Mixes ?? [asked.InView]).InReadingOrder().ToArray();
        var ways = new List<(WayToLook Way, Func<ChartLineage, bool> Fits)>();
        if (!string.IsNullOrWhiteSpace(asked.Filter))
        {
            var found = await finder.Find(new GetChartListQuery(mixes, asked.UserId) { Filter = asked.Filter }, Listed.Charts, cancellationToken);
            var fitting = found.Charts.Select(chart => found.Mixes.Charts[chart].Chart.Id).ToHashSet();
            ways.Add((WayToLook.Fits, chart => fitting.Contains(chart.Id)));
        }

        if (mixes.Length < Enum.GetValues<MixEnum>().Length) ways.Add((WayToLook.Here, chart => mixes.Any(mix => chart.In(mix) != null)));
        ways.Add((WayToLook.All, _ => true));
        var looked = ways.Select(way => new LookedAt<T>(way.Way, way.Fits, made.Where(each => chartsOf(each).Any(way.Fits)).ToArray(), mixes)).ToArray();
        var now = looked.FirstOrDefault(way => way.Way == asked.Way) ?? looked.FirstOrDefault(way => way.Shown.Count > 0) ?? looked[^1];
        return now with { Ways = looked.Select(way => (way.Way, way.Shown.Count)).ToArray() };
    }

    public async Task<TPage> About<TPage>(TPage page, ArtistQuestion asked, Listed of, Person person, IReadOnlyCollection<Chart> shown, CancellationToken cancellationToken)
        where TPage : ArtistPage
    {
        var (_, index) = await songs.Read(cancellationToken);
        var namesake = index.Of(of == Listed.SongArtists ? Listed.StepArtists : Listed.SongArtists).Called(person.Name);
        var years = (of == Listed.SongArtists ? person.Songs.Select(song => index.MixesOf(song.Id)[0]) : person.Charts.Select(chart => chart.On[0].Mix))
            .Distinct().Select(mix => index.Known.Years[mix]).ToArray();
        var onTheMix = person.Charts.Select(chart => chart.In(asked.InView)).OfType<Chart>().ToArray();
        var player = asked.UserId is { } userId
            ? await facts.GetPlayersRecord(shown.Select(chart => chart.Mix).Append(asked.InView).Distinct().ToArray(), userId, cancellationToken)
            : null;
        return (TPage)((ArtistPage)page with
        {
            AlsoAs = person.AlsoAs, HaveMadeMore = index.Of(of).HowManyMadeMoreThan(person), Songs = person.Songs.Count, Charts = person.Charts.Count,
            From = years.Min(), To = years.Max(), ChartsOnTheMix = onTheMix.Length, PassedOnTheMix = player == null ? null : onTheMix.Count(chart => player.BestOn(chart) is { Passed: true }),
            SameName = namesake == null ? null : new PersonInShort(namesake.Name, namesake.Page, namesake.Made), Theirs = player?.TheirsAmong(shown)
        });
    }
}

internal sealed record LookedAt<T>(WayToLook Way, Func<ChartLineage, bool> Fits, IReadOnlyList<T> Shown, IReadOnlyList<MixEnum> Mixes)
{
    public IReadOnlyList<(WayToLook Way, int Count)> Ways { get; init; } = [];
}
