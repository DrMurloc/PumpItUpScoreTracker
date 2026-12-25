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
    private const int ChartsOfAWholeSong = 6;
    private const int ChartsOfAFolder = 5;
    private const int SongsOfAWholeArtist = 4;
    private const int LowestBracketWall = 21;
    private const decimal BracketsOfAWall = .7m;

    private readonly IReadOnlyDictionary<Name, IReadOnlyList<Name>> _artists;
    private readonly IReadOnlyDictionary<Name, Chart> _chartsOfSongs;
    private readonly IReadOnlyDictionary<Name, IReadOnlyList<Name>> _stepArtists;

    public ChartsOfTheYear(Everybody everybody)
    {
        All = everybody.Charts[MixEnum.Phoenix2];
        var charts = All.Values.ToArray();
        var ages = charts.GroupBy(chart => chart.Song.Name)
            .SelectMany(song =>
            {
                var oldest = song.Min(chart => chart.OriginalMix.DisplayOrder());
                return song.Select(chart => (chart.Id, Oldest: oldest));
            }).ToArray();
        Mixes = new MixesOfSongs(charts);
        MixesOnRise = new MixesOfSongs(everybody.Charts[MixEnum.Rise].Values.Concat(everybody.Charts[MixEnum.RiseArcade].Values));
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
        _stepArtists = charts.Select(chart => chart.StepArtist).OfType<Name>().Where(credit => credit != Artists.NoCredit)
            .Distinct().ToDictionary(credit => credit, Artists.OfSteps.Credited);
        _chartsOfSongs = charts.GroupBy(chart => chart.Song.WithoutItsCut())
            .ToDictionary(song => song.Key, song => song.OrderBy(chart => chart.Song.Name != song.Key)
                .ThenBy(chart => chart.Song.Name.ToString(), StringComparer.Ordinal).ThenBy(chart => chart.Id).First());
        Hardmode = everybody.HardmodeCharts;
        OnTheWeeklyBoards = everybody.WeeklyCharts
            .Where(board => board.Week < PlayDay.Of(everybody.Edition.Until)).ToHashSet();

        ThereByTheEndOfIt = charts
            .Where(chart => !(chart.AddedIn?.ReleaseDate >= PlayDay.Of(everybody.Edition.Until))).ToArray();
        BigSongs = ThereByTheEndOfIt.GroupBy(chart => chart.Song.Name)
            .Where(song => song.Count() >= ChartsOfAWholeSong)
            .Select(song => (IReadOnlyList<Chart>)song.ToArray()).ToArray();
        Folders = ThereByTheEndOfIt.Where(chart => chart.IsASingleOrDouble()).GroupBy(chart => chart.Folder())
            .Where(folder => folder.Count() >= ChartsOfAFolder)
            .ToDictionary(folder => folder.Key, folder => (IReadOnlyList<Chart>)folder.ToArray());
        SongsOfArtists = ThereByTheEndOfIt.Select(chart => chart.Song).DistinctBy(song => song.Name)
            .SelectMany(song => Artists.WhoMade(song).Select(artist => (Artist: artist, Song: song.WithoutItsCut())))
            .Distinct().GroupBy(song => song.Artist, song => song.Song)
            .Where(artist => artist.Count() >= SongsOfAWholeArtist)
            .ToDictionary(artist => artist.Key, artist => (IReadOnlyList<Name>)artist.ToArray());
        BracketWalls = charts.Where(chart => chart.Type == ChartType.Single && chart.Level >= LowestBracketWall
                && everybody.BracketShares.GetValueOrDefault(chart.Id) >= BracketsOfAWall)
            .Select(chart => chart.Id).ToHashSet();
    }

    public IReadOnlyDictionary<Guid, Chart> All { get; }

    public IReadOnlyList<Chart> ThereByTheEndOfIt { get; }

    public MixesOfSongs Mixes { get; }

    public MixesOfSongs MixesOnRise { get; }

    public IReadOnlyList<IReadOnlyList<Chart>> BigSongs { get; }

    public IReadOnlyDictionary<Folder, IReadOnlyList<Chart>> Folders { get; }

    public IReadOnlyDictionary<Name, IReadOnlyList<Name>> SongsOfArtists { get; }

    public IReadOnlySet<Guid> BracketWalls { get; }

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

    public IReadOnlyList<Name> StepArtistsOf(Chart chart)
    {
        return chart.StepArtist is { } credit && _stepArtists.TryGetValue(credit, out var artists)
            ? artists
            : Array.Empty<Name>();
    }

    public Chart AChartOf(Name songWithoutItsCut)
    {
        return _chartsOfSongs[songWithoutItsCut];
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
