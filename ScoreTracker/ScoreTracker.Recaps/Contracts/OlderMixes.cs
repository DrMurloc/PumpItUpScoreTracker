using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public static class OlderMixes
{
    public static readonly IReadOnlyDictionary<MixEnum, int> CameOutIn = new Dictionary<MixEnum, int>
    {
        [MixEnum.FirstDanceFloor] = 1999, [MixEnum.SecondUltimateRemix] = 1999, [MixEnum.ThirdObg] = 2000,
        [MixEnum.ObgSeasonEvolution] = 2000, [MixEnum.PerfectCollection] = 2000, [MixEnum.Extra] = 2001,
        [MixEnum.Rebirth] = 2002, [MixEnum.Premiere3] = 2003, [MixEnum.Prex3] = 2003, [MixEnum.Exceed] = 2004,
        [MixEnum.Exceed2] = 2004, [MixEnum.Zero] = 2006, [MixEnum.Nx] = 2006, [MixEnum.Nx2] = 2007,
        [MixEnum.NxAbsolute] = 2008, [MixEnum.Fiesta] = 2010, [MixEnum.FiestaEx] = 2011, [MixEnum.Fiesta2] = 2012,
        [MixEnum.Infinity] = 2013, [MixEnum.Prime] = 2014, [MixEnum.Prime2] = 2016, [MixEnum.XX] = 2019,
        [MixEnum.Phoenix] = 2023, [MixEnum.Phoenix2] = 2026
    };
}
