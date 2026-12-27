using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class OlderPumps
{
    private const int MixesToTell = 10;
    private const int YearsApartToTell = 8;

    public static OlderMixesSlide? Of(TheirYear year)
    {
        var charts = year.Year.Crowd.Charts;
        var (mixes, played) = year.IsOnRiseAlone
            ? (charts.MixesOnRise, year.OnAKeyboard.SelectMany(mix => mix.PassedCharts.Values).Select(passed => passed.Chart))
            : (charts.Mixes, year.Phoenix2.Plays.Concat(year.PhoenixThisYear.Plays).Select(play => play.Chart));
        var songs = played.Select(chart => chart.Song).DistinctBy(song => song.Name).Where(song => mixes.Of(song) != null)
            .ToLookup(song => mixes.Of(song)!.Value, song => song.WithoutItsCut());
        var slide = new OlderMixesSlide(mixes.OlderOnes
            .Select(mix => new SongsOfAMix(mix, songs[mix].Distinct().Count())).ToArray())
        {
            IsOnRise = year.IsOnRiseAlone,
            TwoSongs = TwoSongsYearsApart(year)
        };
        return slide.Form() != OlderMixesForm.OlderPumps || slide.Mixes.Count(mix => mix.Songs > 0) >= MixesToTell ? slide : null;
    }

    private static TwoSongsOfADay? TwoSongsYearsApart(TheirYear year)
    {
        return year.Phoenix2.DatedPlays.GroupBy(play => year.Clock.DayOf(play.At))
            .Select(day => TheOldestAndTheNewestOf(day, year.Year.Crowd.Charts.Mixes)).OfType<(RecapPlay, MixEnum, RecapPlay, MixEnum)>()
            .Select(pair => (Pair: pair, Apart: (pair.Item3.At - pair.Item1.At).Duration()))
            .Select(pair => (Pair: new TwoSongsOfADay(year.Clock.DayOf(pair.Pair.Item1.At),
                new SongOfAMix(pair.Pair.Item1.Chart.Id, pair.Pair.Item2), new SongOfAMix(pair.Pair.Item3.Chart.Id, pair.Pair.Item4),
                Math.Max(1, (int)Math.Round(pair.Apart.TotalMinutes))), pair.Apart))
            .Where(pair => pair.Pair.YearsApart() >= YearsApartToTell)
            .OrderByDescending(pair => pair.Pair.YearsApart()).ThenBy(pair => pair.Apart).ThenBy(pair => pair.Pair.Day)
            .Select(pair => pair.Pair).FirstOrDefault();
    }

    private static (RecapPlay Oldest, MixEnum OldMix, RecapPlay Newest, MixEnum NewMix)? TheOldestAndTheNewestOf(
        IEnumerable<RecapPlay> plays, MixesOfSongs mixes)
    {
        var songs = plays.Select(play => (Play: play, Mix: mixes.Of(play.Chart.Song))).Where(song => song.Mix != null).ToArray();
        if (songs.Length == 0) return null;

        var oldest = songs.MinBy(song => song.Mix!.Value.DisplayOrder());
        var newest = songs.MaxBy(song => song.Mix!.Value.DisplayOrder());
        return (oldest.Play, oldest.Mix!.Value, newest.Play, newest.Mix!.Value);
    }
}
