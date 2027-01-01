using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("The mixes a list offers, in the site’s own order.")]
public static class Mixes
{
    public static readonly IReadOnlyList<MixEnum> Primary = Enum.GetValues<MixEnum>().Where(mix => mix.IsPrimary()).OrderByDescending(mix => mix.DisplayOrder()).ToArray();

    public static readonly IReadOnlyList<(string Name, MixEnum[] Mixes)> Collections =
    [
        ("Prime", [MixEnum.Prime2, MixEnum.Prime]), ("Fiesta", [MixEnum.Fiesta2, MixEnum.FiestaEx, MixEnum.Fiesta]), ("NX", [MixEnum.NxAbsolute, MixEnum.Nx2, MixEnum.Nx]), ("Exceed / Zero", [MixEnum.Zero, MixEnum.Exceed2, MixEnum.Exceed]),
        ("Premiere / Prex", [MixEnum.Prex3, MixEnum.Premiere3, MixEnum.Prex2, MixEnum.Premiere2, MixEnum.Rebirth, MixEnum.Prex, MixEnum.Premiere]),
        ("Classic", [MixEnum.Extra, MixEnum.PerfectCollection, MixEnum.Collection, MixEnum.ObgSeasonEvolution, MixEnum.ThirdObg, MixEnum.SecondUltimateRemix, MixEnum.FirstDanceFloor]), ("American", [MixEnum.Infinity, MixEnum.Pro2, MixEnum.Pro])
    ];

    public static readonly IReadOnlyList<MixEnum> All = [.. Primary, .. Collections.SelectMany(group => group.Mixes)];

    public static readonly IReadOnlyList<MixEnum> MainLine = All.Where(mix => !mix.IsBesideTheMainLine()).OrderBy(mix => mix.DisplayOrder()).ToArray();

    public static readonly IReadOnlyList<MixEnum> Beside = [MixEnum.Rise, MixEnum.RiseArcade, MixEnum.Pro, MixEnum.Pro2, MixEnum.Infinity];
}
