using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleGoals
{
    public const int Best = 988_643;
    public const int BestWithoutNotes = 949_820;
    public const int LowBest = 928_410;
    public const string AGreatHere = "This chart has 904 notes, so a Great costs 440 points. A Good costs as much as two Greats, and a Bad or a Miss more.";
    public const string AGreatThere = "This chart has 1,098 notes, so a Great costs 362 points. A Good costs as much as two Greats, and a Bad or a Miss more.";
    public const string HalfOfYourPeers = "Half of 66 peers got 942,882 or better";

    public static readonly IReadOnlyList<GradeGoal> AfterAPass =
    [
        Of(PhoenixLetterGrade.SSS, 990_000, 4, 2.4m, new(27, 96)) with { Instead = new(Judgment.Miss, 2, 2) },
        new("rival", 993_401) { Player = SamplePlayers.Rocio, Mark = PlayerMark.Rival, Greats = 11, Gain = 4.1m, Place = new(11, 96) },
        Of(PhoenixLetterGrade.SSSPlus, 995_000, 15, 4.8m, new(4, 96)),
        new("pg", 1_000_000) { Greats = 26, Gain = 11.2m, Place = new(1, 96) }
    ];

    public static readonly IReadOnlyList<GradeGoal> FarAway =
    [
        Of(PhoenixLetterGrade.AAPlus, 940_000, 34, 7.8m, new(27, 87)), Of(PhoenixLetterGrade.AAA, 950_000, 64, 14.9m, new(21, 87)),
        new("friend", 953_700) { Player = SamplePlayers.Luzia, Mark = PlayerMark.Community, Greats = 74, Gain = 17.3m, Place = new(19, 87) }, Of(PhoenixLetterGrade.AAAPlus, 960_000, 93, 21.6m, new(14, 87))
    ];

    public static readonly IReadOnlyList<GradeGoal> BeforeAPass =
    [
        Of(PhoenixLetterGrade.AAAPlus, 960_000, 110, 19m, new(20, 67)), Of(PhoenixLetterGrade.AAA, 950_000, 137, 14m, new(29, 67)),
        Of(PhoenixLetterGrade.AAPlus, 940_000, 165, 10m, new(37, 67)), Of(PhoenixLetterGrade.AA, 920_000, 220, 5.4m, new(49, 67))
    ];

    public static readonly IReadOnlyList<GradeGoal> WithoutNotes =
    [
        Of(PhoenixLetterGrade.AAA, 950_000, null, 2.1m, new(43, 85)), new("friend", 951_207) { Player = SamplePlayers.Quadrant, Mark = PlayerMark.Community, Gain = 3.3m, Place = new(42, 85) },
        Of(PhoenixLetterGrade.AAAPlus, 960_000, null, 9.8m, new(31, 85)), Of(PhoenixLetterGrade.S, 970_000, null, 18m, new(18, 85))
    ];

    private static GradeGoal Of(PhoenixLetterGrade grade, int score, int? greats, decimal gain, Standing place) => new(grade.GetName(), score) { Grade = grade, Greats = greats, Gain = gain, Place = place };
}
