using System.ComponentModel;
using System.Reflection;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Enums;

public enum PhoenixLetterGrade
{
    [ScoreRange(0, 449999)] [Modifier(.4)] F,

    [ScoreRange(450000, 549999)] [Modifier(.5)]
    D,

    [ScoreRange(550000, 649999)] [Modifier(.6)]
    C,

    [ScoreRange(650000, 749999)] [Modifier(.7)]
    B,

    [ScoreRange(750000, 824999)] [Modifier(.8)]
    A,

    [ScoreRange(825000, 899999)] [Modifier(.9)] [Description("A+")]
    APlus,

    [ScoreRange(900000, 924999)] [Modifier(1)]
    AA,

    [ScoreRange(925000, 949999)] [Modifier(1.05)] [Description("AA+")]
    AAPlus,

    [ScoreRange(950000, 959999)] [Modifier(1.10)]
    AAA,

    [ScoreRange(960000, 969999)] [Modifier(1.15)] [Description("AAA+")]
    AAAPlus,

    [ScoreRange(970000, 974999)] [Modifier(1.20)]
    S,

    [ScoreRange(975000, 979999)] [Modifier(1.26)] [Description("S+")]
    SPlus,

    [ScoreRange(980000, 984999)] [Modifier(1.32)]
    SS,

    [ScoreRange(985000, 989999)] [Modifier(1.38)] [Description("SS+")]
    SSPlus,

    [ScoreRange(990000, 994999)] [Modifier(1.44)]
    SSS,

    [ScoreRange(995000, 1000000)] [Modifier(1.50)] [Description("SSS+")]
    SSSPlus
}

[ExcludeFromCodeCoverage]
internal sealed class ScoreRangeAttribute : Attribute
{
    public ScoreRangeAttribute(int minimumScore, int maximumScore)
    {
        MinimumScore = minimumScore;
        MaximumScore = maximumScore;
    }

    public PhoenixScore MinimumScore { get; }
    public PhoenixScore MaximumScore { get; }
}

[ExcludeFromCodeCoverage]
internal sealed class ModifierAttribute : Attribute
{
    public ModifierAttribute(double modifier)
    {
        Modifier = modifier;
    }

    public double Modifier { get; }
}

[ExcludeFromCodeCoverage]
public static class PhoenixLetterGradeHelperMethods
{
    private static readonly IDictionary<PhoenixLetterGrade, ScoreRangeAttribute> CachedRanges = Enum
        .GetValues<PhoenixLetterGrade>()
        .ToDictionary(g => g,
            g => typeof(PhoenixLetterGrade).GetField(g.ToString())?.GetCustomAttribute<ScoreRangeAttribute>() ??
                 throw new Exception($"Score Range not set up for {g}"));

    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, int> Phoenix2Floors =
        new Dictionary<PhoenixLetterGrade, int>
        {
            [PhoenixLetterGrade.F] = 0,
            [PhoenixLetterGrade.D] = 500000,
            [PhoenixLetterGrade.C] = 600000,
            [PhoenixLetterGrade.B] = 700000,
            [PhoenixLetterGrade.A] = 800000,
            [PhoenixLetterGrade.APlus] = 900000,
            [PhoenixLetterGrade.AA] = 920000,
            [PhoenixLetterGrade.AAPlus] = 940000,
            [PhoenixLetterGrade.AAA] = 950000,
            [PhoenixLetterGrade.AAAPlus] = 960000,
            [PhoenixLetterGrade.S] = 970000,
            [PhoenixLetterGrade.SPlus] = 975000,
            [PhoenixLetterGrade.SS] = 980000,
            [PhoenixLetterGrade.SSPlus] = 985000,
            [PhoenixLetterGrade.SSS] = 990000,
            [PhoenixLetterGrade.SSSPlus] = 995000
        };

    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, int> Phoenix1Floors =
        CachedRanges.ToDictionary(kv => kv.Key, kv => (int)kv.Value.MinimumScore);

    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, int> RiseFloors =
        new Dictionary<PhoenixLetterGrade, int>
        {
            [PhoenixLetterGrade.F] = 0,
            [PhoenixLetterGrade.D] = 500000,
            [PhoenixLetterGrade.C] = 550000,
            [PhoenixLetterGrade.B] = 650000,
            [PhoenixLetterGrade.A] = 750000,
            [PhoenixLetterGrade.AA] = 900000,
            [PhoenixLetterGrade.S] = 950000,
            [PhoenixLetterGrade.SS] = 970000,
            [PhoenixLetterGrade.SSS] = 990000
        };

    private static readonly IReadOnlyDictionary<GradeLadder, IReadOnlyDictionary<PhoenixLetterGrade, int>> Floors =
        new Dictionary<GradeLadder, IReadOnlyDictionary<PhoenixLetterGrade, int>>
        {
            [GradeLadder.Phoenix1] = Phoenix1Floors,
            [GradeLadder.Phoenix2] = Phoenix2Floors,
            [GradeLadder.Rise] = RiseFloors
        };

    private static readonly IReadOnlyDictionary<GradeLadder, IReadOnlyList<(PhoenixLetterGrade Grade, int Floor)>>
        FloorsDescending = Floors.ToDictionary(kv => kv.Key,
            kv => (IReadOnlyList<(PhoenixLetterGrade, int)>)kv.Value.Select(f => (f.Key, f.Value))
                .OrderByDescending(x => x.Item2).ToArray());

    private static readonly IDictionary<string, PhoenixLetterGrade> Parser =
        Enum.GetValues<PhoenixLetterGrade>().ToDictionary(e => e.GetName());

    private static GradeLadder LadderOf(MixEnum mix)
    {
        return MixProfiles.For(mix).GradeLadder;
    }

    public static PhoenixScore GetMinimumScoreFor(this PhoenixLetterGrade letterGrade, MixEnum mix)
    {
        return Floors[LadderOf(mix)].TryGetValue(letterGrade, out var floor)
            ? floor
            : throw new ArgumentOutOfRangeException(nameof(letterGrade), letterGrade,
                "The mix's grade ladder has no such grade");
    }

    public static PhoenixScore GetMaximumScoreFor(this PhoenixLetterGrade letterGrade, MixEnum mix)
    {
        var floors = FloorsDescending[LadderOf(mix)];
        for (var i = 0; i < floors.Count; i++)
            if (floors[i].Grade == letterGrade)
                return i == 0 ? 1_000_000 : floors[i - 1].Floor - 1;
        throw new ArgumentOutOfRangeException(nameof(letterGrade), letterGrade,
            "The mix's grade ladder has no such grade");
    }

    public static PhoenixLetterGrade LetterGradeFor(this PhoenixScore score, MixEnum mix)
    {
        return FloorsDescending[LadderOf(mix)].First(f => (int)score >= f.Floor).Grade;
    }

    public static IReadOnlyList<PhoenixLetterGrade> LadderFor(MixEnum mix)
    {
        return FloorsDescending[LadderOf(mix)].Select(f => f.Grade).Reverse().ToArray();
    }

    public static double GetModifier(this PhoenixLetterGrade enumValue)
    {
        return typeof(PhoenixLetterGrade).GetField(enumValue.ToString())?.GetCustomAttribute<ModifierAttribute>()?
            .Modifier ?? throw new Exception($"Phoenix letter grade {enumValue} is missing an attribute");
    }

    public static PhoenixLetterGrade? TryParse(string? value)
    {
        return value == null ? null : Parser.ContainsKey(value) ? Parser[value] : null;
    }

    public static string GetName(this PhoenixLetterGrade enumValue)
    {
        return typeof(PhoenixLetterGrade).GetField(enumValue.ToString())?.GetCustomAttribute<DescriptionAttribute>()
            ?.Description ?? enumValue.ToString();
    }
}
