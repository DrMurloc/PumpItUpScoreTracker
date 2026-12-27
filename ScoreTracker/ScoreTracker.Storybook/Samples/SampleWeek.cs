using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleWeek
{
    public const string Open = "s21";
    public const string Rivals = "Rivals";

    private const int Best = 992_418;
    private const int FromPlaceToPlace = 2_317;

    private static readonly string[] OfTheRivals = ["d23", "s21", "d21", "s19", "d18", "s17", "d16"];

    public static readonly IReadOnlyList<DeckKey> Keys =
    [
        D(27, "Paradoxx", 3, PlayerMark.Community), S(26, "Paradoxx", 0), D(26, "Achluoias", 2), D(25, "1950", 1), S(24, "Neo Catharsis", 5, PlayerMark.Community), D(24, "Ultimatum", 0),
        S(23, "Kokugen Kairou Labyrinth", 2), D(23, "Odin", 4, PlayerMark.Rival), S(22, "Underworld ft. Skizzo (PIU Edit.)", 6, PlayerMark.Community), D(22, "Altale", 3),
        S(21, "Digitalis", 17, PlayerMark.Rival) with { YourPlace = 6, Hint = "3,310 to #5" }, D(21, "Iolite Sky", 9, PlayerMark.Rival) with { YourPlace = 3, Hint = "5,204 to #2" }, S(20, "8 6", 7, PlayerMark.Community) with { Hint = "Your best would be #4" },
        FromHome(D(20, "Murdoch vs Otada", 5)), S(19, "STAGER", 13, PlayerMark.Rival) with { YourPlace = 1, Hint = "First by 1,877" }, D(19, "INFINITY", 4), S(18, "Scorpion King", 0), D(18, "Viyella's Nightmare", 14, PlayerMark.Rival) with { YourPlace = 5, Hint = "912 to #4" },
        S(17, "Darkside of The Mind", 8, PlayerMark.Rival), D(17, "Gargoyle", 6, PlayerMark.Community), S(16, "See", 2, PlayerMark.Community), D(16, "Clematis Rapsodia", 10, PlayerMark.Rival), S(15, "Vacuum", 5), D(15, "Telling Fortune Flower", 7, PlayerMark.Community),
        S(14, "Little Munchkin", 0), FromHome(D(14, "Escape", 3)), S(13, "Chase Me", 1), D(13, "Spooky Macaron", 0), S(12, "Good Night - FULL SONG -", 0), FromHome(D(12, "Full Moon", 1)), S(11, "Further", 0), D(11, "Cycling!", 2),
        S(10, "F(R)IEND", 1), D(10, "Another Truth", 0), CoOp(2, "Le Grand Bleu", 0), CoOp(3, "Cross Over feat. LyuU", 2), FromHome(new DeckKey("daily", SampleCharts.S("8 6", 20)) { Players = 4, YourPlace = 2, Daily = true })
    ];

    public static readonly IReadOnlyList<DeckKey> KeysOfRivals = Keys.Select(key => OfTheRivals.Contains(key.Id)
        ? key with { Players = Math.Min(key.Players, 3), YourPlace = key.YourPlace == null ? null : 1, Hint = null } : key with { Players = 0, Sign = PlayerMark.None, Country = null, YourPlace = null, Hint = null, Off = true }).ToArray();

    public static readonly PlayerGroups OnlyRivals = new([new PlayerGroup("rivals", Rivals)], "rivals");

    public static readonly PlayerGroups EveryoneOrRivals = new([new PlayerGroup("everyone", "Everyone"), .. OnlyRivals.All], "rivals");

    public static readonly IReadOnlyList<DeckKey> KeysInGroups = Keys.Zip(KeysOfRivals, (key, ofRivals) => key with { InGroups = new Dictionary<string, DeckKey> { ["rivals"] = ofRivals } }).ToArray();

    public static readonly IReadOnlyList<DeckKey> KeysOnRise = Keys.Where(key => key.Chart.Type != ChartType.CoOp && !key.Daily)
        .Select(key => key with { Chart = key.Chart with { Mix = MixEnum.Rise, Type = key.Chart.Type == ChartType.Double ? ChartType.HalfDouble : key.Chart.Type } }).ToArray();

    public static IReadOnlyList<SampleEntry> BoardOf(DeckKey key)
    {
        var at = Keys.TakeWhile(each => each.Id != key.Id).Count();
        var others = SampleRanking.All.Where(entry => entry.Mark == PlayerMark.None).Skip(20 + at * 17).Select(entry => entry.Player);
        var known = key.Sign == PlayerMark.None ? null : key.Sign == PlayerMark.Rival ? SamplePlayers.Twistr : SamplePlayers.Otterpop;
        return others.Take(key.Players).Select((player, i) => (i + 1 == key.YourPlace, i == 1) switch
        {
            (true, _) => Entry(SamplePlayers.Nightjar, i, at) with { Mark = PlayerMark.You },
            (_, true) when known != null => Entry(known, i, at) with { Mark = key.Sign },
            _ => Entry(player, i, at)
        }).ToArray();
    }

    private static SampleEntry Entry(PlayerCard player, int place, int chart) => SampleEntry.With(player, place + 1, Best - chart * 411 - place * FromPlaceToPlace - place * place * 97, SampleChartBoard.Likely(Best - chart * 411 - place * FromPlaceToPlace)) with { Proof = ScoreProof.Imported };

    private static DeckKey S(int level, string song, int players, PlayerMark sign = PlayerMark.None) => new($"s{level}", SampleCharts.S(song, level)) { Players = players, Sign = sign };

    private static DeckKey D(int level, string song, int players, PlayerMark sign = PlayerMark.None) => new($"d{level}", SampleCharts.D(song, level)) { Players = players, Sign = sign };

    private static DeckKey CoOp(int people, string song, int players) => new($"coop{people}", SampleCharts.Of(song, ChartType.CoOp, people)) { Players = players };

    private static DeckKey FromHome(DeckKey key) => key with { Country = "United States", Flag = SamplePlayers.FlagOf("United States") };
}
