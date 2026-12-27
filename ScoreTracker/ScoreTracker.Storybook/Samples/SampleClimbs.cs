using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleClimbs
{
    public const double LevelNine = 17_100;
    public const double LevelTen = 17_700;

    public static readonly IReadOnlyList<ClimbStep> ToATitle = From(17_104, 6, 4, 38, 9, 2, 41, 14, 52, 63, 73, 3, 1, 27, 36, 44, 58, 31, 17, 40, 62);

    public static readonly IReadOnlyList<BarMark> TheTitle = [new("LV.10, 17,700", LevelTen)];

    public static readonly IReadOnlyList<ClimbStep> InAFolder = From(0, 2, 1, 0, 3, 1, 4, 2, 5, 3, 6, 4, 8, 3, 13);

    public static readonly IReadOnlyList<BarMark> EveryTier = [new("20%", 11), new("40%", 22), new("60%", 33), new("80%", 44), new("100%", 55)];

    public static readonly IReadOnlyList<ClimbStep> ThreeBestScores = From(953_200, 3_140, 5_425, 870);

    public static readonly IReadOnlyList<BarMark> TheNextGrades = [new("AAA+, 960,000", 960_000), new("S, 970,000", 970_000)];

    public static readonly IReadOnlyList<ClimbStep> TheFirst = From(0, 8);

    public static readonly IReadOnlyList<BarMark> TheFirstTier = [new("20%", 14)];

    public static readonly IReadOnlyList<ClimbStep> ManyLevelsAtOnce = From(0, 120, 340, 95, 210, 1_480);

    public static readonly IReadOnlyList<BarMark> TenLevels = Enumerable.Range(1, 10).Select(level => new BarMark($"LV.{level}", level * 250)).ToArray();

    public static readonly IReadOnlyList<Try> PassedOnTheFifth =
    [
        new(38, "19 Oct", "Stage break, 38% in"), new(60, "19 Oct", "Stage break, 60% in"), new(12, "27 Oct", "Walk off, 12% in"), new(81, "2 Nov", "Stage break, 81% in"), new(100, "9 Nov", "951,284")
    ];

    public static readonly IReadOnlyList<Try> StillOpen = [new(24, "5 Sep", "Stage break, 24% in"), new(71, "5 Sep", "Stage break, 71% in"), new(66, "14 Nov", "Stage break, 66% in"), new(100, "21 Nov", "Broken at 884,130")];

    public static readonly IReadOnlyList<Try> EachOnADayOfItsOwn =
    [
        new(19, "3 Aug", "Stage break, 19% in"), new(33, "11 Aug", "Stage break, 33% in"), new(31, "24 Aug", "Stage break, 31% in"), new(57, "6 Sep", "Stage break, 57% in"),
        new(48, "19 Sep", "Walk off, 48% in"), new(83, "3 Oct", "Stage break, 83% in"), new(90, "17 Oct", "Stage break, 90% in"), new(100, "8 Nov", "938,417")
    ];

    public static readonly IReadOnlyList<Try> InOneEvening = [new(44, "21 Nov", "Stage break, 44% in"), new(92, "21 Nov", "Stage break, 92% in"), new(100, "21 Nov", "946,052")];

    public static IReadOnlyList<ClimbStep> From(double start, params double[] added)
    {
        var steps = new List<ClimbStep>();
        foreach (var by in added)
        {
            var before = steps.Count == 0 ? start : steps[^1].After;
            steps.Add(new ClimbStep(before, before + by));
        }

        return steps;
    }
}
