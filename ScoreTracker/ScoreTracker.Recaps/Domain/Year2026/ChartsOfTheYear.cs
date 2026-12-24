using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class ChartsOfTheYear
{
    private readonly IReadOnlyDictionary<Name, IReadOnlyList<Name>> _artists;

    public ChartsOfTheYear(Everybody everybody)
    {
        var charts = everybody.Charts[MixEnum.Phoenix2].Values.ToArray();
        var ages = charts.GroupBy(chart => chart.Song.Name)
            .SelectMany(song =>
            {
                var oldest = song.Min(chart => chart.OriginalMix.DisplayOrder());
                return song.Select(chart => (chart.Id, Oldest: oldest));
            }).ToArray();
        OfNewSongs = ages.Where(chart => chart.Oldest == MixEnum.Phoenix2.DisplayOrder())
            .Select(chart => chart.Id).ToHashSet();
        FromBeforeFiesta = ages.Where(chart => chart.Oldest < MixEnum.Fiesta.DisplayOrder())
            .Select(chart => chart.Id).ToHashSet();

        var titles = Phoenix2TitleList.BuildList().OfType<ISpecificChartTitle>().ToLookup(title => title.SongName);
        ThatCarryATitle = charts.Where(chart => titles[chart.Song.Name].Any(title => title.AppliesToChart(chart)))
            .Select(chart => chart.Id).ToHashSet();

        PlayedLeast = charts.Where(chart => chart.IsASingleOrDouble() && !OfNewSongs.Contains(chart.Id))
            .GroupBy(chart => (chart.Type, (int)chart.Level))
            .SelectMany(folder => LeastPlayedHalfOf(folder, everybody.Popularity))
            .ToHashSet();
        _artists = charts.Select(chart => chart.Song.Artist).Distinct()
            .ToDictionary(credit => credit, Artists.OfSongs.Credited);
        Hardmode = everybody.HardmodeCharts;
        OnTheWeeklyBoards = everybody.WeeklyCharts
            .Where(board => board.Week < PlayDay.Of(everybody.Edition.Until)).ToHashSet();
    }

    public IReadOnlySet<Guid> OfNewSongs { get; }

    public IReadOnlySet<Guid> FromBeforeFiesta { get; }

    public IReadOnlySet<Guid> ThatCarryATitle { get; }

    public IReadOnlySet<Guid> PlayedLeast { get; }

    public IReadOnlySet<Guid> Hardmode { get; }

    public IReadOnlySet<WeeklyBoardChart> OnTheWeeklyBoards { get; }

    public IReadOnlyList<Name> ArtistsOf(Song song)
    {
        return _artists[song.Artist];
    }

    private static IEnumerable<Guid> LeastPlayedHalfOf(IEnumerable<Chart> folder,
        IReadOnlyDictionary<Guid, double> averagePlaces)
    {
        var places = folder.Where(chart => averagePlaces.ContainsKey(chart.Id))
            .Select(chart => (chart.Id, Place: averagePlaces[chart.Id])).ToArray();
        return places.Where(chart =>
            {
                var morePlayed = places.Count(other => other.Place < chart.Place);
                var asMuchOrMorePlayed = places.Count(other => other.Place <= chart.Place);
                return morePlayed + asMuchOrMorePlayed + 1 > places.Length;
            })
            .Select(chart => chart.Id);
    }
}
