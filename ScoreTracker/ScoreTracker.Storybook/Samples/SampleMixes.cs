using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleMixes
{
    private static readonly int[] OnTheMainLine = [12, 20, 40, 60, 85, 100, 75, 95, 110, 90, 190, 160, 125, 170, 230, 290, 320, 450, 560, 680, 1180, 1700, 2150, 2540, 3200, 4010, 4570, 4940];

    public static readonly IReadOnlyDictionary<MixEnum, int> Charts = new Dictionary<MixEnum, int>(Mixes.MainLine.Zip(OnTheMainLine, KeyValuePair.Create)) { [MixEnum.Rise] = 3210, [MixEnum.RiseArcade] = 2460, [MixEnum.Infinity] = 2600 };

    public static readonly IReadOnlyDictionary<MixEnum, int> Passed = new Dictionary<MixEnum, int> { [MixEnum.Exceed2] = 40, [MixEnum.NxAbsolute] = 72, [MixEnum.Prime2] = 510, [MixEnum.XX] = 970, [MixEnum.Phoenix] = 1280, [MixEnum.Phoenix2] = 1660 };

    public static readonly IReadOnlyDictionary<MixEnum, int> Found = Mixes.All.Where(Charts.ContainsKey).ToDictionary(mix => mix, mix => mix switch
    {
        MixEnum.PerfectCollection or MixEnum.Extra or MixEnum.Premiere => 4,
        MixEnum.Exceed or MixEnum.Exceed2 or MixEnum.Zero => 7,
        MixEnum.Infinity => 9,
        _ => mix.IsBesideTheMainLine() ? 0 : 6
    });

    public static IReadOnlyList<MixEnum> Between(MixEnum first, MixEnum last) => Mixes.MainLine.Where(mix => mix.DisplayOrder() >= first.DisplayOrder() && mix.DisplayOrder() <= last.DisplayOrder()).ToArray();

    public static string Named(IReadOnlyList<MixEnum> mixes) => mixes.Count == 1 ? mixes[0].GetShortName() : $"{mixes[0].GetShortName()} to {mixes[^1].GetShortName()}";
}
