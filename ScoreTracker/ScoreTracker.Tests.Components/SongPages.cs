using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.Components;

internal static class SongPages
{
    public static readonly KnownMixes Known = new([Prex3, Exceed, Fiesta2, Infinity, Prime, Prime2, XX, Phoenix, Rise, Phoenix2],
        new Dictionary<MixEnum, int?> { [Prex3] = 2003, [Exceed] = 2004, [Fiesta2] = 2012, [Infinity] = 2013, [Prime] = 2014, [Prime2] = 2016, [XX] = 2019, [Phoenix] = 2023, [Rise] = 2025, [Phoenix2] = 2026 },
        new Dictionary<MixEnum, VersionStamp?> { [Prime2] = new(Prime2, "1.00.0", new DateOnly(2016, 11, 13), 10) });

    public static readonly Song GoodNight = ASong("Good Night", "Dreamcatcher") with { Bpm = Bpm.From(135), Duration = new TimeSpan(0, 1, 58), Channel = Channel.KPop };

    public static Song ASong(string name, string artist, SongType type = SongType.Arcade) =>
        new(name, type, new Uri($"https://piuimages.test/{ChartSlugs.SlugifySong(name)}.png"), TimeSpan.Zero, artist, null);

    public static ChartOfASong AChart(Song song, ChartType type, MixEnum shownOn, string? steps, params ChartOnAMix[] life)
    {
        var shown = life.First(on => on.Mix == shownOn);
        var chart = new Chart(Guid.NewGuid(), life[0].Mix, song, type, shown.Level, shownOn, steps == null ? null : (Name?)Name.From(steps), null, shown.Slot);
        return new ChartOfASong(chart with { Home = new ChartHome(shownOn, shown.Level, shown.Slot) }, life);
    }

    public static ChartOnAMix On(MixEnum mix, int level, int? score = null, XXLetterGrade? letter = null, LegacySlot? slot = null) =>
        new(mix, level, slot, score == null && letter == null ? null : new ChartSearchMyState(score, null, null, letter, null, false, true, DateTimeOffset.UnixEpoch));

    public static SongInShort InShort(string name, string artist, params MixEnum[] mixes) => InShort(ASong(name, artist), mixes);

    public static SongInShort InShort(Song song, params MixEnum[] mixes) => new(song, mixes, [AChart(song, ChartType.Single, mixes[^1], null, On(mixes[^1], 9)).Chart]) { Credit = By(song.Artist) };

    public static IReadOnlyList<CreditPiece> By(string artist, string root = "/Artists") => artist == "Unknown" ? [] : [new CreditPiece(artist, artist, $"{root}/{ChartSlugs.SlugifySong(artist)}")];

    public static SongPage OfGoodNight(bool withBests = false)
    {
        var hard = AChart(GoodNight, ChartType.Single, Phoenix2, "EXC", On(Prime2, 19), On(XX, 20, letter: withBests ? XXLetterGrade.SS : null), On(Phoenix, 20), On(Phoenix2, 20, withBests ? 971_204 : null));
        var easy = AChart(GoodNight, ChartType.Double, Phoenix2, null, On(Phoenix, 7), On(Phoenix2, 8));
        var gone = AChart(GoodNight, ChartType.DoublePerformance, XX, "HUCAR", On(Prime2, 3), On(XX, 3));
        return new SongPage(GoodNight, [Prime2, XX, Phoenix, Phoenix2], [hard, easy, gone])
        {
            Artists = ["Dreamcatcher"],
            Credit = By("Dreamcatcher"),
            Rarity = new SongRarity(SongRarityKind.MoreCharts, 2),
            OtherCuts = [InShort(ASong("Good Night - SHORT CUT -", "Dreamcatcher", SongType.ShortCut), Phoenix)],
            Story =
            [
                new SongStoryLine([Prime2], true, [new SongStoryEvent(SongEvent.ArrivesWith, [new ChartInAStory(hard.Chart with { Mix = Prime2, Level = 19 })])]),
                new SongStoryLine([XX], true, [new SongStoryEvent(SongEvent.Uprated, [new ChartInAStory(hard.Chart with { Mix = XX }, hard.Chart with { Mix = Prime2, Level = 19 })])]),
                new SongStoryLine([Phoenix], false, []),
                new SongStoryLine([Phoenix2], true, [])
            ],
            MoreByItsArtists = [new SongsByAnArtist("Dreamcatcher", [.. Enumerable.Range(1, 11).Select(at => InShort($"Song {at}", "Dreamcatcher", at == 1 ? [Prime2, XX] : [Prime2, Phoenix2]))], "/Artists/dreamcatcher")],
            CameWith = new SongsOfTheSameUpdate(Prime2, new VersionStamp(Prime2, "1.04.0", new DateOnly(2017, 5, 1), 40), false, 7, [InShort("Cross Ray", "Doin", Prime2)])
        };
    }
}
