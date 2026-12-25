using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components.Theming;

internal static class PictureShapes
{
    public const double Bubble = 1.212;
    public const double RoundBubble = 1;
    public const double Letter = 1.531;
    public const double Plate = 2;
    public const double Command = 1.245;
    public const double Flag = 1.571;

    private static readonly IReadOnlyDictionary<(string Set, ChartType Type), double> NarrowerBubbles = new Dictionary<(string Set, ChartType Type), double> { [("Phoenix", ChartType.Single)] = 1.177 };

    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, double> WiderLetters = new Dictionary<PhoenixLetterGrade, double>
    {
        [PhoenixLetterGrade.AAA] = 2.031, [PhoenixLetterGrade.AAAPlus] = 2.223, [PhoenixLetterGrade.SSSPlus] = 2.223
    };

    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, double> RiseLetters = new Dictionary<PhoenixLetterGrade, double>
    {
        [PhoenixLetterGrade.F] = .67, [PhoenixLetterGrade.D] = .653, [PhoenixLetterGrade.C] = .683, [PhoenixLetterGrade.B] = .8, [PhoenixLetterGrade.A] = .667,
        [PhoenixLetterGrade.AA] = .889, [PhoenixLetterGrade.S] = .846, [PhoenixLetterGrade.SS] = 1.187, [PhoenixLetterGrade.SSS] = 1.377
    };

    private static readonly IReadOnlyDictionary<PhoenixPlate, double> RiseMarks = new Dictionary<PhoenixPlate, double>
    {
        [PhoenixPlate.SuperbGame] = 3.221, [PhoenixPlate.UltimateGame] = 1.369, [PhoenixPlate.PerfectGame] = 2.075
    };

    private static readonly IReadOnlyDictionary<string, double> BlankBefore = new Dictionary<string, double>
    {
        ["S"] = .22, ["A"] = .2, ["B"] = .19, ["C"] = .17, ["D"] = .17, ["F"] = .24, ["S+"] = .08, ["A+"] = .07, ["AAA"] = .11
    };

    private static readonly IReadOnlyDictionary<MixEnum, double> Logos = new Dictionary<MixEnum, double>
    {
        [MixEnum.Phoenix2] = 2.523, [MixEnum.Phoenix] = 2.136, [MixEnum.XX] = 2.159, [MixEnum.Rise] = 2.659, [MixEnum.RiseArcade] = 2.659
    };

    public static double Of(MixEnum mix, ChartType type) =>
        MixProfiles.For(mix).Art.BubbleFolder is not { } set || GamePictures.IsPerformance(type) ? RoundBubble : NarrowerBubbles.GetValueOrDefault((set, type), Bubble);

    public static double Of(MixEnum mix, PhoenixLetterGrade grade, bool isBroken) =>
        HasLettersOfItsOwn(mix) ? RiseLetters.GetValueOrDefault(grade, Letter)
        : isBroken ? Letter
        : WiderLetters.GetValueOrDefault(grade, Letter);

    public static double Of(MixEnum mix, PhoenixPlate plate) => HasLettersOfItsOwn(mix) ? RiseMarks.GetValueOrDefault(plate, Plate) : Plate;

    public static double LeanOf(string? grade) => BlankBefore.GetValueOrDefault(grade ?? "");

    public static double? OfLogo(MixEnum mix) => Logos.TryGetValue(mix, out var wide) ? wide : null;

    private static bool HasLettersOfItsOwn(MixEnum mix) => MixProfiles.For(mix).Art.ScoreArtFolder != null;
}
