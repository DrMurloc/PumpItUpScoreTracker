using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleMixes
{
    private static readonly int[] OnTheMainLine = [10, 20, 40, 60, 80, 100, 70, 90, 110, 80, 200, 170, 120, 180, 220, 280, 310, 460, 550, 670, 1200, 1700, 2100, 2500, 3200, 4000, 4500, 5000];

    public static readonly IReadOnlyDictionary<MixEnum, int> Charts = new Dictionary<MixEnum, int>(Mixes.MainLine.Zip(OnTheMainLine, KeyValuePair.Create)) { [MixEnum.Rise] = 3200, [MixEnum.RiseArcade] = 2400, [MixEnum.Infinity] = 2600 };

    public static readonly IReadOnlyDictionary<MixEnum, int> Passed = new Dictionary<MixEnum, int> { [MixEnum.Exceed2] = 30, [MixEnum.NxAbsolute] = 80, [MixEnum.Prime2] = 500, [MixEnum.XX] = 1000, [MixEnum.Phoenix] = 1300, [MixEnum.Phoenix2] = 1700 };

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
