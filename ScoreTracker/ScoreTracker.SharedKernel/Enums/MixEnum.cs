using System.ComponentModel;
using System.Reflection;

namespace ScoreTracker.SharedKernel.Enums;

public enum MixEnum
{
    XX,
    Phoenix,

    [Description("Phoenix 2")] Phoenix2,

    [Description("The 1st Dance Floor")] FirstDanceFloor,
    [Description("2nd Ultimate Remix")] SecondUltimateRemix,
    [Description("3rd O.B.G")] ThirdObg,
    [Description("The O.B.G / Season Evolution")] ObgSeasonEvolution,
    [Description("The Collection")] Collection,
    [Description("The Perfect Collection")] PerfectCollection,
    Extra,
    [Description("The Premiere")] Premiere,
    [Description("The Prex")] Prex,
    [Description("The Rebirth")] Rebirth,
    [Description("The Premiere 2")] Premiere2,
    [Description("The Prex 2")] Prex2,
    [Description("The Premiere 3")] Premiere3,
    [Description("The Prex 3")] Prex3,
    Exceed,
    [Description("Exceed 2")] Exceed2,
    Zero,
    [Description("NX / New Xenesis")] Nx,
    [Description("NX2 / Next Xenesis")] Nx2,
    [Description("NX Absolute")] NxAbsolute,
    Fiesta,
    [Description("Fiesta EX")] FiestaEx,
    [Description("Fiesta 2")] Fiesta2,
    Prime,
    [Description("Prime 2")] Prime2,
    Infinity,
    Pro,
    [Description("Pro 2")] Pro2,

    Rise,
    [Description("Rise Arcade")] RiseArcade
}

[ExcludeFromCodeCoverage]
public static class MixEnumHelperMethods
{
    public static string GetName(this MixEnum enumValue)
    {
        return typeof(MixEnum).GetField(enumValue.ToString())?.GetCustomAttribute<DescriptionAttribute>()
            ?.Description ?? enumValue.ToString();
    }

    public static bool UsesLegacyScoring(this MixEnum enumValue)
    {
        return MixProfiles.For(enumValue).ScoringModel == ScoringModel.Legacy;
    }

    public static bool IsPrimary(this MixEnum enumValue)
    {
        return enumValue is MixEnum.XX or MixEnum.Phoenix or MixEnum.Phoenix2 or MixEnum.Rise or MixEnum.RiseArcade;
    }

    public static int DisplayOrder(this MixEnum enumValue)
    {
        return enumValue switch
        {
            MixEnum.FirstDanceFloor => 10,
            MixEnum.SecondUltimateRemix => 20,
            MixEnum.ThirdObg => 30,
            MixEnum.ObgSeasonEvolution => 40,
            MixEnum.Collection => 50,
            MixEnum.PerfectCollection => 60,
            MixEnum.Extra => 70,
            MixEnum.Premiere => 80,
            MixEnum.Prex => 90,
            MixEnum.Rebirth => 100,
            MixEnum.Premiere2 => 110,
            MixEnum.Prex2 => 120,
            MixEnum.Premiere3 => 130,
            MixEnum.Prex3 => 140,
            MixEnum.Exceed => 150,
            MixEnum.Exceed2 => 160,
            MixEnum.Zero => 170,
            MixEnum.Nx => 180,
            MixEnum.Pro => 185,
            MixEnum.Nx2 => 190,
            MixEnum.NxAbsolute => 200,
            MixEnum.Pro2 => 205,
            MixEnum.Fiesta => 210,
            MixEnum.FiestaEx => 220,
            MixEnum.Fiesta2 => 230,
            MixEnum.Infinity => 235,
            MixEnum.Prime => 240,
            MixEnum.Prime2 => 250,
            MixEnum.XX => 260,
            MixEnum.Phoenix => 270,
            MixEnum.RiseArcade => 274,
            MixEnum.Rise => 276,
            MixEnum.Phoenix2 => 280,
            _ => 0
        };
    }

    public static uint GetAccentColor(this MixEnum enumValue)
    {
        return enumValue switch
        {
            MixEnum.Phoenix => 0x1D9BCCu,
            MixEnum.Phoenix2 => 0x6CA832u,
            MixEnum.XX => 0xD49D3Bu,
            MixEnum.Rise => 0xFFC61Au,
            MixEnum.RiseArcade => 0x5AC5DEu,
            _ => 0x6E8CA0u
        };
    }
}
