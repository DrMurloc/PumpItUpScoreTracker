using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed record SampleMonth(PlayerCard Player, double Level, IReadOnlyList<ChartItem> Counted, int Points) : BoardEntry(Player, MixEnum.Phoenix2)
{
    private static readonly IReadOnlyDictionary<string, int> YourPlace = new Dictionary<string, int> { ["Combined"] = 23, ["Singles"] = 19, ["Doubles"] = 27 };

    private static readonly (PlayerCard Player, double Level, (string Chart, int Score, string Plate, int Worth)[] Best)[] Others =
    [
        (SamplePlayers.Twistr, 24.02,
        [
            ("Paradoxx S26", 947_683, "FG", 390), ("Neo Catharsis S25", 969_931, "TG", 387), ("Achluoias S24", 984_096, "MG", 384), ("SONIC BOOM S23", 991_395, "SG", 375), ("Viyella's Nightmare S23", 989_246, "MG", 372), ("Cleaner - SHORT CUT - S22", 998_565, "EG", 371),
            ("See S22", 996_183, "SG", 369), ("Odin D23", 990_177, "SG", 367), ("Star Command D23", 988_673, "MG", 364), ("What Happened D23", 986_609, "MG", 364), ("The Reverie S21", 998_976, "EG", 363), ("Giselle D22", 996_487, "SG", 362)
        ]),
        (SamplePlayers.Luzia, 23.86,
        [
            ("ERRORCODE: 0 S25", 959_421, "TG", 382), ("Achluoias S24", 977_003, "TG", 381), ("Chimera S23", 990_025, "SG", 375), ("Viyella's Nightmare S23", 992_064, "SG", 375), ("Cross Over feat. LyuU S22", 995_753, "SG", 369), ("Demon of Laplace D23", 990_891, "SG", 367),
            ("Destr0yer S22", 994_972, "SG", 367), ("Altale D23", 989_861, "MG", 364), ("Acquire S21", 996_917, "EG", 363), ("Big Daddy D23", 984_637, "MG", 362), ("Underworld ft. Skizzo (PIU Edit.) D22", 995_061, "SG", 362), ("The End of the World ft. Skizzo S20", 999_751, "UG", 357)
        ]),
        (SamplePlayers.Brackets, 23.31,
        [
            ("1950 S25", 951_576, "TG", 382), ("Further S24", 972_922, "TG", 378), ("SONIC BOOM S23", 984_990, "MG", 369), ("Chimera S23", 982_104, "MG", 369), ("Rush-More S22", 992_592, "SG", 367), ("4NT S22", 994_462, "SG", 367),
            ("Point Break D23", 985_723, "MG", 364), ("Scorpion King D23", 981_586, "TG", 361), ("Gargoyle - FULL SONG - S21", 994_751, "SG", 360), ("Hi Bi D22", 991_312, "SG", 360), ("Meteo5cience (GADGET mix) D22", 989_087, "MG", 357), ("Good Night S20", 998_476, "EG", 356)
        ])
    ];

    private static readonly string[] Yours =
    [
        "Gargoyle - FULL SONG - S21", "Star Command D23", "Doppelganger S22", "Curiosity Overdrive S20", "Dancing S20", "Hi Bi D22", "Telling Fortune Flower S21", "Destr0yer S22", "PARADOXX - SHORT CUT - S21", "Giselle D22", "Beethoven Influenza S21", "Cycling! D20"
    ];

    public static SampleMonth[] October(string board)
    {
        var others = Others.Select(each => new SampleMonth(each.Player, each.Level, each.Best.Select(best => Of(best.Chart, each.Player, best.Score, best.Plate, best.Worth)).Where(item => Is(item, board)).ToArray(), each.Best.Where(best => Is(SampleScores.On(best.Chart, MixEnum.Phoenix2), board)).Sum(best => best.Worth)))
            .Where(each => each.Counted.Count > 0).OrderByDescending(each => each.Points).Select((each, at) => each with { Place = at + 1 }).ToArray();
        if (others.Length == 0) return [];
        var yours = Yours.Select(chart => SampleScores.On(chart, MixEnum.Phoenix2)).Where(item => Is(item, board)).ToArray();
        return [.. others, new SampleMonth(SamplePlayers.Nightjar, 22.13, yours, yours.Sum(item => int.Parse(item.Value!))) { Place = YourPlace[board] }];
    }

    private static ChartItem Of(string chart, PlayerCard player, int score, string plate, int worth) =>
        SampleScores.On(chart, MixEnum.Phoenix2) with { Score = new ScoreEntry(score, (PhoenixPlate?)PhoenixPlateHelperMethods.ParseShorthand(plate)), Value = $"{worth}", ScoreOf = player, Yours = [] };

    private static bool Is(ChartItem item, string board) => board switch
    {
        "Singles" => item.Chart.Type == ChartType.Single,
        "Doubles" => item.Chart.Type == ChartType.Double,
        "Co-op" => item.Chart.Type == ChartType.CoOp,
        _ => true
    };
}
