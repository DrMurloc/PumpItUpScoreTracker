using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleTitles
{
    public const int Tracked = 1689;
    public const int Needed = 990_000;

    public static readonly IReadOnlyList<SampleLadder> Skill =
    [
        Ladder("BRACKET", [118, 97, 52, 41, 27, 24, 19, 12, 4, 3, 3], D("Allegro Furioso", 20, 991_078), S("Mad5cience", 20, 990_127), S("Pop Sequence", 21, 973_728), S("Meteo5cience (GADGET mix)", 21, 968_147), S("Phalanx “RS2018 edit”", 22, 938_805),
            D("Meteo5cience (GADGET mix)", 22, 948_013), D("What Happened", 23, 954_255), D("Scorpion King", 23, 945_672), D("Phalanx “RS2018 edit”", 24), D("Hymn of Golden Glory - SHORT CUT -", 24)),
        Ladder("DRILL", [402, 377, 318, 240, 171, 96, 58, 44, 17, 6, 6], S("Hellfire", 15, 997_737), S("Vook", 16, 998_503), S("Gun Rock", 17, 995_361), S("Moonlight", 18, 994_274), S("Vacuum", 19, 990_675), S("Guitar Man", 20, 981_659),
            S("WI-EX-DOC-VA", 21, 959_348), S("Overblow", 21, 961_833), S("Sorceress Elise", 22, 932_035), S("Death Moon - SHORT CUT -", 23)),
        Ladder("GIMMICK", [355, 341, 296, 262, 190, 143, 88, 71, 25, 11, 11], S("STAGER", 17, 997_117), S("Ugly Dee", 17, 997_855), S("Rock the house - SHORT CUT -", 18, 994_710), S("Come to Me", 18, 996_323), S("Miss S’ story", 19, 993_174),
            S("Nakakapagpabagabag", 19, 990_532), S("8 6", 20, 994_289), S("Tales of Pumpnia", 20, 975_312), S("CHAOS AGAIN", 21, 944_699), S("Everybody Got 2 Know", 21)),
        Ladder("RUN S", [389, 372, 330, 251, 188, 102, 63, 39, 14, 5, 5], S("Switronic", 15, 998_820), S("Super Fantasy", 16, 996_442), S("Pavane", 17, 995_861), S("Gothique Resonance", 18, 992_111), S("Bee", 19, 990_254), S("Jupin - SHORT CUT -", 20, 976_968),
            S("Horang Pungryuga", 21, 952_631), S("Conflict", 22, 928_982), S("Gargoyle - FULL SONG -", 23), S("Final Audition Ep. 2-X", 24))
    ];

    public static readonly IReadOnlyList<(string Name, TitleStep[] Steps)> Bosses =
    [
        Boss("PHOENIX", S("1948", 26), D("1948", 29)), Boss("XX", S("ERRORCODE: 0", 25, 888_180), D("1949", 28)), Boss("PRIME", S("Paradoxx", 26, 855_091), D("Paradoxx", 28)),
        Boss("FIESTA2", S("Ignis Fatuus(DM Ashura Mix)", 22, 952_932), D("Ignis Fatuus(DM Ashura Mix)", 25)), Boss("FIESTA EX", S("Vacuum Cleaner", 25), D("Vacuum Cleaner", 26)), Boss("FIESTA", S("Vacuum", 23, 924_645), D("Vacuum", 25))
    ];

    public static readonly IReadOnlyList<TitleStep> Alone =
    [
        new("GRAND DADDY", StepState.OfficialOnly) { Chart = S("Big Daddy", 21).Chart }, new("PERFECT BREAKER", StepState.OfficialOnly) { Chart = S("Gargoyle - FULL SONG -", 21).Chart },
        new("GOD OF CONTROL", StepState.Earned) { Chart = S("Gargoyle - FULL SONG -", 21).Chart, Rarity = Components.Theming.RarityBand.Sapphire }, new("PUMP IS A SENSE", StepState.Working) { Chart = D("Love is a Danger Zone", 21).Chart, Progress = .72 },
        new("CHEATER", StepState.OfficialOnly), new("DOGE MAJOR STOCKHOLDER", StepState.OfficialOnly) { Chart = D("Waltz of Doge", 20).Chart }
    ];

    public static TitleStep[] Steps(string family, string states) => states.Split('|').Select(step => step.Split(':')).Select(step => Step(family, step[0], step.ElementAtOrDefault(1))).ToArray();

    public static TitleStep Step(string family, string words, string? state = null) => new(char.IsAsciiDigit(words[0]) ? $"[{family}] LV.{words}" : $"[{family}] {words}", state switch
    {
        null => StepState.NotYet, "earned" => StepState.Earned, "official" => StepState.OfficialOnly, _ => StepState.Working
    }) { Words = words, Progress = int.TryParse(state, out var percent) ? percent / 100.0 : 0 };

    private static SampleLadder Ladder(string name, int[] holders, params SampleAsk[] asks)
    {
        var earned = asks.Count(ask => ask.Score >= Needed);
        return new SampleLadder(name, [.. asks.Select((ask, at) => Step(name, $"{at + 1}", ask.Score >= Needed ? "earned" : null)), Step(name, "EXPERT", $"{earned * 10}")], asks, holders);
    }

    private static (string, TitleStep[]) Boss(string mix, params SampleAsk[] two) =>
        (mix, two.Zip(["SINGLE", "DOUBLE"], (ask, kind) => new TitleStep($"[{mix}] {kind} BOSS BREAKER", ask.Score == null ? StepState.NotYet : StepState.Earned) { Chart = ask.Chart }).ToArray());

    private static SampleAsk S(string song, int level, int? score = null) => new(SampleCharts.Of(song, ChartType.Single, level), score);

    private static SampleAsk D(string song, int level, int? score = null) => new(SampleCharts.Of(song, ChartType.Double, level), score);
}

public sealed record SampleLadder(string Name, IReadOnlyList<TitleStep> Steps, IReadOnlyList<SampleAsk> Asks, IReadOnlyList<int> Holders)
{
    public int Earned => Steps.Count(step => step.State == StepState.Earned);
}

public sealed record SampleAsk(Chart Chart, int? Score);
