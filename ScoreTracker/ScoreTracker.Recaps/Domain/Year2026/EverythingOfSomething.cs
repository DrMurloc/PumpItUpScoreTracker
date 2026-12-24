using ScoreTracker.Domain.Models.Titles.Phoenix2;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class EverythingOfSomething
{
    private static readonly int TitlesThereAre = Phoenix2TitleList.BuildList().Count();

    public static Deed? EverySongOfAnArtist(PlayersYear year)
    {
        if (!year.HasFiftyPlays) return null;

        var plays = year.Phoenix2.DatedPlays.Count > 0 ? year.Phoenix2.DatedPlays : year.Phoenix2.Plays;
        var played = plays.Select(play => play.Chart.Song).DistinctBy(song => song.Name)
            .Select(song => song.WithoutItsCut()).ToHashSet();
        return year.Crowd.Charts.SongsOfArtists.Where(artist => artist.Value.All(played.Contains))
            .OrderByDescending(artist => artist.Value.Count).ThenBy(artist => artist.Key.ToString(), StringComparer.Ordinal)
            .Select(artist => new Deed { Artist = artist.Key, Number = artist.Value.Count })
            .FirstOrDefault();
    }

    public static Deed? EveryChartOfASong(PlayersYear year)
    {
        return year.Crowd.Charts.BigSongs
            .Where(song => song.All(year.Phoenix2.HasPassed))
            .OrderByDescending(song => song.Count).ThenBy(song => song[0].Song.Name.ToString(), StringComparer.Ordinal)
            .Select(song => new Deed
            {
                Chart = song.OrderByDescending(chart => (int)chart.Level).ThenBy(chart => chart.Type).First(),
                Number = song.Count
            })
            .FirstOrDefault();
    }

    public static Deed? NearlyAFolder(PlayersYear year)
    {
        return FoldersPassed(year).Where(folder => folder.Passed * 10 >= folder.Charts * 9)
            .OrderByDescending(folder => folder.Passed / (double)folder.Charts)
            .ThenByDescending(folder => folder.Charts).ThenByDescending(folder => folder.Folder.Level)
            .Select(folder => new Deed { Folder = folder.Folder, Number = folder.Passed, Of = folder.Charts })
            .FirstOrDefault();
    }

    public static Deed? AWholeFolder(PlayersYear year)
    {
        return FoldersPassed(year).Where(folder => folder.Passed == folder.Charts)
            .OrderByDescending(folder => folder.Charts).ThenByDescending(folder => folder.Folder.Level)
            .Select(folder => new Deed { Folder = folder.Folder, Number = folder.Passed, Of = folder.Charts })
            .FirstOrDefault();
    }

    public static Deed? MoreThanATenthOfTheCoOpsForTwo(PlayersYear year)
    {
        var (passed, coOps) = CoOpsForTwo(year);
        return passed * 10 > coOps ? new Deed { Number = passed, Of = coOps } : null;
    }

    public static Deed? MoreThanHalfOfTheCoOpsForTwo(PlayersYear year)
    {
        var (passed, coOps) = CoOpsForTwo(year);
        return passed * 2 > coOps ? new Deed { Number = passed, Of = coOps } : null;
    }

    public static Deed? AQuarterOfTheTitles(PlayersYear year)
    {
        var held = year.Player.Titles.Count;
        return held * 4 >= TitlesThereAre ? new Deed { Number = held, Of = TitlesThereAre } : null;
    }

    public static Deed? MoreThanHalfOfTheTitles(PlayersYear year)
    {
        var held = year.Player.Titles.Count;
        return held * 2 > TitlesThereAre ? new Deed { Number = held, Of = TitlesThereAre } : null;
    }

    public static Deed? ATitleHardlyAnybodyHolds(PlayersYear year, Others others)
    {
        var titled = others.WithATitle(year.Person) + 1;
        return year.Player.Titles.Select(title => (Title: title, Holders: others.Holding(title, year.Person) + 1))
            .Where(title => title.Holders * 100 < titled)
            .OrderBy(title => title.Holders).ThenBy(title => title.Title.ToString(), StringComparer.Ordinal)
            .Select(title => new Deed { Title = title.Title, Number = title.Holders, Of = titled })
            .FirstOrDefault();
    }

    private static IEnumerable<(Folder Folder, int Passed, int Charts)> FoldersPassed(PlayersYear year)
    {
        return year.Crowd.Charts.Folders.Select(folder =>
            (folder.Key, folder.Value.Count(year.Phoenix2.HasPassed), folder.Value.Count));
    }

    private static (int Passed, int All) CoOpsForTwo(PlayersYear year)
    {
        var coOps = year.Crowd.Charts.ThereByTheEndOfIt.Where(chart => chart.IsACoOpForTwo()).ToArray();
        return (coOps.Count(year.Phoenix2.HasPassed), coOps.Length);
    }
}
