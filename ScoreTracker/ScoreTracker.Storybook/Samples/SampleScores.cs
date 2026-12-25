using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleScores
{
    private const int Counts = 50;

    public static readonly IReadOnlyList<SampleScore> All =
    [
        new(SampleCharts.S("Cleaner - SHORT CUT -", 22), 986_593, "MG", 364.07, 1, TierColor.Highest, "5/90 2/3 1/9 3/36 4/58"),
        new(SampleCharts.D("Odin", 23), 982_276, "TG", 361.13, 2, TierColor.Highest, "11/94 3/4 3/13 2/40 8/61"),
        new(SampleCharts.S("4NT", 22), 977_427, "SG", 359.66, 3, TierColor.VeryHigh, "1/94 1/4 1/12 1/39 1/60"),
        new(SampleCharts.D("Altale", 23), 975_169, "RG", 357.7, 8, TierColor.VeryHigh, "23/91 3/3 5/11 9/38 15/57"),
        new(SampleCharts.S("8 6 - FULL SONG -", 21), 992_696, "TG", 358.56, 7, TierColor.VeryHigh, "34/89 3/4 6/12 14/37 22/57"),
        new(SampleCharts.S("PRiMA MATERiA", 21), 990_068, "MG", 359.04, 4, TierColor.VeryHigh, "40/82 4/4 7/12 17/34 25/52"),
        new(SampleCharts.S("Paradoxx", 26), 855_091, "FG", 358.96, 6, TierColor.VeryHigh, "12/75 2/4 3/12 6/32 8/48"),
        new(SampleCharts.S("The End of the World ft. Skizzo", 20), 1_000_000, "PG", 357.2, 9, TierColor.High, "1/89 1/4 1/12 1/37 1/55"),
        new(SampleCharts.D("Point Break", 23), 973_542, "TG", 356.23, 18, TierColor.High, "17/86 3/4 4/12 7/35 10/55"),
        new(SampleCharts.S("See", 22), 972_898, "MG", 356.72, 11, TierColor.High, "18/77 2/4 4/12 8/32 12/49"),
        new(SampleCharts.S("Caprice of DJ Otada", 21), 988_643, "MG", 356.64, 16, TierColor.High, "34/96 3/4 6/13 10/41 20/60"),
        new(SampleCharts.S("Good Night - FULL SONG -", 21), 985_939, "MG", 356.64, 14, TierColor.High, "40/86 4/4 7/12 17/36 25/55"),
        new(SampleCharts.S("The Reverie", 21), 989_982, "MG", 356.64, 13, TierColor.High, "19/87 2/3 4/12 6/35 12/54"),
        new(SampleCharts.S("YOU AND I", 21), 986_938, "MG", 356.64, 15, TierColor.High, "29/72 3/4 6/12 12/30 19/46"),
        new(SampleCharts.S("Gargoyle - FULL SONG -", 21), 989_455, "MG", 356.64, 17, TierColor.High, "47/88 4/4 8/12 20/37 30/56"),
        new(SampleCharts.S("Curiosity Overdrive", 20), 997_927, "EG", 355.79, 21, TierColor.High, "8/81 2/4 2/12 4/34 5/52"),
        new(SampleCharts.S("Spooky Macaron", 20), 998_569, "MG", 353.91, 29, TierColor.High, "26/74 3/4 5/12 11/31 17/47"),
        new(SampleCharts.D("Star Command", 23), 971_066, "MG", 356.72, 12, TierColor.High, "31/80 2/3 6/10 12/33 20/51"),
        new(SampleCharts.D("Demon of Laplace", 23), 970_024, "TG", 356.23, 19, TierColor.High, "36/78 3/4 7/10 14/31 22/49"),
        new(SampleCharts.D("Hi Bi", 22), 984_877, "MG", 354.24, 27, TierColor.Average, "21/76 3/4 4/12 9/32 14/49"),
        new(SampleCharts.D("That Kitty (PIU Edit.)", 22), 980_996, "MG", 354.24, 28, TierColor.Average, "44/92 4/4 7/12 19/39 28/59"),
        new(SampleCharts.S("INFINITY", 21), 983_768, "MG", 354.24, 26, TierColor.Average, "17/85 2/4 3/12 8/36 11/54"),
        new(SampleCharts.S("Telling Fortune Flower", 21), 981_771, "TG", 353.76, 31, TierColor.Average, "35/78 4/4 7/12 15/33 22/50"),
        new(SampleCharts.S("Glimmer Gleam", 21), 980_923, "MG", 354.24, 25, TierColor.Average, "45/94 4/4 7/12 19/39 29/60"),
        new(SampleCharts.S("Achluoias", 24), 928_410, "TG", 354.64, 23, TierColor.Average, "36/87 3/4 6/12 15/37 23/56"),
        new(SampleCharts.D("Iolite Sky", 21), 995_391, "MG", 353.91, 30, TierColor.Average, "4/94 1/4 2/13 2/40 3/61"),
        new(SampleCharts.S("Dancing", 20), 996_080, "EG", 355.79, 20, TierColor.Average, "35/73 4/4 7/12 15/31 22/47"),
        new(SampleCharts.D("Underworld ft. Skizzo (PIU Edit.)", 22), 976_598, "MG", 351.84, 38, TierColor.Low, "51/89 4/4 8/12 21/37 32/57"),
        new(SampleCharts.S("PARADOXX - SHORT CUT -", 21), 976_668, "TG", 351.36, 48, TierColor.Low, "26/82 3/4 5/12 11/34 17/52"),
        new(SampleCharts.D("Giselle", 22), 975_520, "TG", 351.36, 49, TierColor.Low, "32/75 3/4 6/12 14/32 20/48"),
        new(SampleCharts.S("Acquire", 21), 975_687, "MG", 351.84, 35, TierColor.Low, "21/91 2/4 4/12 9/38 14/58"),
        new(SampleCharts.S("Little Munchkin", 21), 976_313, "MG", 351.84, 37, TierColor.Low, "30/84 3/4 6/12 13/35 19/54"),
        new(SampleCharts.S("Dream To Nightmare", 21), 976_428, "MG", 351.84, 36, TierColor.Low, "26/77 3/4 5/12 11/32 17/49"),
        new(SampleCharts.D("F(R)IEND", 21), 990_676, "MG", 351.56, 46, TierColor.Low, "20/93 2/4 4/12 9/39 13/60"),
        new(SampleCharts.S("Pneumonoultramicroscopicsilicovolcanoconiosis ft. Kagamine Len/GUMI", 20), 994_167, "MG", 351.56, 42, TierColor.Low, "50/86 4/4 9/12 21/36 32/55"),
        new(SampleCharts.D("ALiVE", 21), 992_458, "SG", 352.03, 34, TierColor.Low, "31/79 3/4 6/12 13/33 20/51"),
        new(SampleCharts.S("Good Night", 20), 992_823, "MG", 351.56, 44, TierColor.Low, "45/72 4/4 9/12 19/30 29/46"),
        new(SampleCharts.S("Kokugen Kairou Labyrinth", 20), 990_403, "MG", 351.56, 43, TierColor.Low, "63/88 4/4 10/12 26/37 40/56"),
        new(SampleCharts.S("Chase Me", 20), 990_102, "SG", 352.03, 32, TierColor.Low, "40/81 4/4 7/12 17/34 26/52"),
        new(SampleCharts.S("8 6", 20), 994_289, "MG", 351.56, 45, TierColor.Low, "42/74 4/4 8/12 18/31 26/47"),
        new(SampleCharts.S("Rush-More", 22), 969_418, "TG", 351.33, 50, TierColor.Low, "48/90 4/4 8/12 20/38 31/58"),
        new(SampleCharts.S("Paved Garden", 22), 966_026, "MG", 351.82, 41, TierColor.Low, "51/83 4/4 9/12 21/35 32/53"),
        new(SampleCharts.S("Destr0yer", 22), 960_791, "MG", 351.82, 40, TierColor.VeryLow, "55/76 4/4 10/12 23/32 35/49"),
        new(SampleCharts.S("Beethoven Influenza", 21), 973_004, "MG", 349.44, null, TierColor.Lowest, "56/92 4/4 9/12 24/39 36/59"),
        new(SampleCharts.S("Ultimatum", 21), 973_414, "TG", 348.96, null, TierColor.Lowest, "50/85 4/4 9/12 21/36 32/54"),
        new(SampleCharts.D("GLORIA", 21), 987_699, "TG", 348.74, null, TierColor.Average, "31/94 3/4 5/13 13/40 21/61"),
        new(SampleCharts.D("Darkside of The Mind", 21), 985_045, "MG", 349.21, null, TierColor.Average, "47/94 4/4 7/12 20/39 30/60"),
        new(SampleCharts.D("Nostalgia", 21), 987_090, "SG", 349.68, null, TierColor.Average, "56/87 4/4 9/12 24/37 36/56"),
        new(SampleCharts.D("Another Truth", 21), 985_614, "TG", 348.74, null, TierColor.Average, "58/80 4/4 10/12 25/34 37/51"),
        new(SampleCharts.D("Feel My Happiness", 21), 982_757, "MG", 346.86, null, TierColor.Average, "30/73 3/4 6/12 13/31 19/47"),
        new(SampleCharts.D("Murdoch vs Otada", 21), 980_050, "MG", 346.86, null, TierColor.Average, "45/89 4/4 8/12 19/37 29/57"),
        new(SampleCharts.D("Appassionata", 21), 983_943, "MG", 346.86, null, TierColor.Average, "17/82 2/4 4/12 7/34 11/52"),
        new(SampleCharts.D("Showdown", 21), 980_508, "MG", 346.86, null, TierColor.Average, "37/75 4/4 7/12 16/32 24/48"),
        new(SampleCharts.D("The Last Rebellion", 21), 982_264, "MG", 346.86, null, TierColor.Average, "39/91 4/4 7/12 16/38 25/58"),
        new(SampleCharts.D("TRICKL4SH 220", 20), 996_003, "MG", 346.38, null, TierColor.Average, "19/84 2/4 4/12 8/35 12/54"),
        new(SampleCharts.D("What Happened", 23), 954_255, "FG", 345.94, null, TierColor.Average, "70/83 4/4 10/11 27/36 40/52"),
        new(SampleCharts.D("Solve My Hurt", 23), 959_959, "FG", 345.94, null, TierColor.Average, "70/93 4/4 11/12 29/39 45/60"),
        new(SampleCharts.D("Dement ~After Legend~", 20), 991_013, "MG", 344.08, null, TierColor.Average, "18/86 2/4 4/12 8/36 12/55"),
        new(SampleCharts.D("Cycling!", 20), 986_835, "MG", 341.78, null, TierColor.Low, "33/79 3/4 6/12 14/33 21/51"),
        new(SampleCharts.D("Gargoyle", 20), 986_540, "SG", 342.24, null, TierColor.Low, "33/72 4/4 7/12 14/30 21/46"),
        new(SampleCharts.D("Nakakapagpabagabag", 20), 986_731, "FG", 340.86, null, TierColor.Low, "19/88 2/4 4/12 8/37 12/56"),
        new(SampleCharts.D("Scorpion King", 23), 945_672, "FG", 341.04, null, TierColor.Low, "52/79 4/4 9/11 20/34 31/48"),
        new(SampleCharts.D("Le Grand Bleu", 20), 984_693, "TG", 339.02, null, TierColor.VeryLow, "22/74 3/4 5/12 10/31 14/47"),
        new(SampleCharts.D("Meteo5cience (GADGET mix)", 22), 948_013, "FG", 334.08, null, TierColor.Lowest, "19/90 2/4 4/12 8/38 12/58"),
        new(SampleCharts.D("Indestructible", 22), 936_257, "RG", 328.8, null, TierColor.Lowest, "25/83 3/4 5/12 11/35 16/53"),
        new(SampleCharts.S("Necromancy", 20), 985_046, "MG", 349.21, null, TierColor.Low, "38/76 4/4 7/12 16/32 24/49"),
        new(SampleCharts.S("Solve My Hurt - SHORT CUT -", 20), 987_158, "MG", 349.21, null, TierColor.Low, "36/92 3/4 6/12 15/39 23/59"),
        new(SampleCharts.S("Viyella's Nightmare", 23), 949_820, "TG", 348.5, null, TierColor.Low, "43/85 4/4 8/12 18/36 27/54"),
        new(SampleCharts.S("MilK", 20), 984_207, "MG", 346.86, null, TierColor.Low, "60/78 4/4 11/12 25/33 38/50"),
        new(SampleCharts.S("Neo Catharsis", 25), 850_511, "RG", 345.6, null, TierColor.VeryLow, "16/94 2/4 3/12 7/39 10/60"),
        new(SampleCharts.S("1950", 25), 856_249, "RG", 345.6, null, TierColor.VeryLow, "32/87 3/4 6/12 14/37 21/56"),
        new(SampleCharts.S("Escape", 21), 969_796, "TG", 344.16, null, TierColor.Lowest, "21/80 3/4 4/12 9/34 14/51"),
        new(SampleCharts.S("Vacuum", 21), 961_390, "FG", 343.68, null, TierColor.Lowest, "18/73 2/4 4/12 8/31 12/47"),
        new(SampleCharts.S("HTTP", 21), 963_423, "FG", 343.68, null, TierColor.Lowest, "37/89 3/4 6/12 16/37 24/57"),
        new(SampleCharts.S("Full Moon", 21), 960_794, "FG", 343.68, null, TierColor.Lowest, "71/82 4/4 12/12 29/34 45/52"),
        new(SampleCharts.S("Chimera", 23), 936_620, "RG", 340, null, TierColor.Lowest, "14/75 2/4 3/12 6/32 9/48"),
        new(SampleCharts.S("Clematis Rapsodia", 22), 967_457, "MG", 351.82, 39, TierColor.None, "53/91 4/4 9/12 22/38 34/58"),
        new(SampleCharts.S("Further", 24), null, null, null, null, TierColor.None, ""),
        new(SampleCharts.S("BSPower Explosion", 21), 962_952, "MG", 344.64, null, TierColor.None, "69/77 4/4 12/12 28/32 43/49"),
        new(SampleCharts.S("Cross Over feat. LyuU", 22), 959_565, "TG", 346.43, null, TierColor.None, "71/93 4/4 11/12 30/39 45/60"),
        new(SampleCharts.S("ERRORCODE: 0", 25), 888_180, null, null, null, TierColor.None, "25/86 3/4 5/12 11/36 16/55"),
        new(SampleCharts.S("SONIC BOOM", 23), 926_077, "FG", 340.5, null, TierColor.None, "35/79 4/4 7/12 15/33 23/51"),
        new(SampleCharts.S("STAGER", 19), null, null, null, null, TierColor.None, "20/72 3/4 4/12 9/30 13/46") { IsPassedElsewhere = true },
        new(SampleCharts.D("Big Daddy", 23), null, null, null, null, TierColor.None, "40/66 3/3 6/8 15/27 24/42"),
        new(SampleCharts.S("Altale", 21), 992_762, "MG", 359.04, 5, TierColor.VeryHigh, "14/81 2/4 3/12 6/34 9/52"),
        new(SampleCharts.S("Doppelganger", 22), 974_471, "MG", 356.72, 10, TierColor.High, "21/74 3/4 5/12 9/31 13/47"),
        new(SampleCharts.D("8 6 - FULL SONG -", 23), 972_709, "RG", 355.25, 22, TierColor.High, "35/90 3/4 6/12 15/38 23/58"),
        new(SampleCharts.S("Solve My Hurt", 21), 980_329, "MG", 354.24, 24, TierColor.Average, "21/83 2/4 4/12 9/35 14/53"),
        new(SampleCharts.WithoutAPicture, 994_994, "SG", 352.03, 33, TierColor.Low, "20/76 3/4 4/12 9/32 13/49"),
        new(SampleCharts.S("Paradoxx", 21), 977_193, "TG", 351.36, 47, TierColor.Low, "26/92 3/4 5/12 11/39 17/59")
    ];

    public static readonly IReadOnlyList<(TierColor Color, string Name, IReadOnlyList<SampleScore> Charts)> Tiers = new[]
        {
            (TierColor.Highest, "Highest"), (TierColor.VeryHigh, "Very High"), (TierColor.High, "High"), (TierColor.Average, "Average"), (TierColor.Low, "Low"), (TierColor.VeryLow, "Very Low"), (TierColor.Lowest, "Lowest"), (TierColor.None, "Not Rated")
        }
        .Select(tier => (tier.Item1, tier.Item2, (IReadOnlyList<SampleScore>)All.Where(score => score.Tier == tier.Item1).OrderBy(score => score.Rank ?? 99).ThenByDescending(score => score.Worth ?? 0).ToArray())).ToArray();

    public static readonly IReadOnlyList<SampleScore> TopFifty = All.Where(score => score.Rank <= Counts).OrderBy(score => score.Rank).ToArray();

    private static readonly IReadOnlyDictionary<string, SampleScore> ByName = All.ToDictionary(score => score.Name);

    public static SampleScore Of(string chart) => ByName[chart];

    public static SampleScore Of(Chart chart) => All.First(score => score.Chart.Id == chart.Id);

    public static ChartItem On(string chart, MixEnum mix) => Of(chart).In(mix);

    public static ChartItem WithoutItsPicture(this ChartItem item) =>
        item with { Chart = item.Chart with { Song = item.Chart.Song with { ImagePath = new Uri(item.Chart.Song.ImagePath + SamplePictures.DidNotCome) } } };
}

public sealed record SampleScore(Chart Chart, int? Number, string? Plate, double? Worth, int? Rank, TierColor Tier, string Peers)
{
    private static readonly (PeerGroup Group, string Name)[] Groups = [(PeerGroup.Rivals, "Rivals"), (PeerGroup.Community, "NorCal Pump"), (PeerGroup.Country, "United States"), (PeerGroup.CompetitiveLevel, "Competitive level ±0.5")];

    public bool IsPassedElsewhere { get; init; }

    public string Name => $"{Chart.Song.Name} {Chart.DifficultyString}";

    public ScoreEntry? Entry => Number is not { } number ? null : Plate == null ? new ScoreEntry(number, ScoreResult.Broken) : new ScoreEntry(number, (PhoenixPlate?)PhoenixPlateHelperMethods.ParseShorthand(Plate));

    public ScoreEntry? EntryOn(MixEnum mix) => mix.UsesLegacyScoring() && Number is { } number ? new ScoreEntry(LetterOnXX(number), number, Plate == null) : Entry;

    private static XXLetterGrade LetterOnXX(int number) => number switch { >= 990_000 => XXLetterGrade.SSS, >= 980_000 => XXLetterGrade.SS, >= 970_000 => XXLetterGrade.S, _ => XXLetterGrade.A };

    public PeerStanding? Standing
    {
        get
        {
            var places = Peers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(place => place.Split('/').Select(int.Parse).ToArray()).ToArray();
            return Number == null || places is not [var all, .. var groups] ? null
                : new PeerStanding(all[1] - 1, all[1] - 1, all[0] - 1, groups.Zip(Groups, (place, group) => new PeerBoard(group.Group, group.Name, place[1] - 1, place[1] - 1, place[0] - 1)).ToArray());
        }
    }

    public string PlaceAmongPeers => $"#{Standing!.Ahead + 1} of {Standing.Passed + 1} peers";

    public string PlaceInTheTopFifty => $"#{Rank} in your top 50";

    public ChartItem In(MixEnum mix) => new(Chart, mix)
    {
        Score = EntryOn(mix), Standing = Standing, Value = Worth is { } worth ? Math.Round(worth, MidpointRounding.AwayFromZero).ToString("N0") : null,
        Yours = Rank != null ? [ChartState.Top50, ChartState.Passed] : Plate != null ? [ChartState.Passed] : Number != null ? [ChartState.Played] : IsPassedElsewhere ? [ChartState.PassedElsewhere] : [ChartState.None]
    };
}
