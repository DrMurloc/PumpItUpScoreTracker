using System.Web;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.Navigation;

public static class MixChoices
{
    public static readonly IReadOnlyList<MixEnum> Primary = Enum.GetValues<MixEnum>()
        .Where(m => m.IsPrimary())
        .OrderByDescending(m => m.DisplayOrder())
        .ToArray();

    public static readonly IReadOnlyList<(string Label, MixEnum[] Mixes)> Collections = new[]
    {
        ("Prime", new[] { MixEnum.Prime2, MixEnum.Prime }),
        ("Fiesta", new[] { MixEnum.Fiesta2, MixEnum.FiestaEx, MixEnum.Fiesta }),
        ("NX", new[] { MixEnum.NxAbsolute, MixEnum.Nx2, MixEnum.Nx }),
        ("Exceed / Zero", new[] { MixEnum.Zero, MixEnum.Exceed2, MixEnum.Exceed }),
        ("Premiere / Prex", new[]
        {
            MixEnum.Prex3, MixEnum.Premiere3, MixEnum.Prex2, MixEnum.Premiere2,
            MixEnum.Rebirth, MixEnum.Prex, MixEnum.Premiere
        }),
        ("Classic", new[]
        {
            MixEnum.Extra, MixEnum.PerfectCollection, MixEnum.Collection,
            MixEnum.ObgSeasonEvolution, MixEnum.ThirdObg, MixEnum.SecondUltimateRemix, MixEnum.FirstDanceFloor
        }),
        ("American", new[] { MixEnum.Infinity, MixEnum.Pro2, MixEnum.Pro })
    };

    public static string AddressOf(MixEnum mix, string returnUrl)
    {
        return $"/Mix/Set?mix={mix}&redirectUrl={HttpUtility.UrlEncode(returnUrl)}";
    }

    public static string LogoFor(MixEnum mix)
    {
        return mix switch
        {
            MixEnum.RiseArcade => "/img/mixes/rise.png",
            _ => $"/img/mixes/{mix.ToString().ToLowerInvariant()}.png"
        };
    }
}
