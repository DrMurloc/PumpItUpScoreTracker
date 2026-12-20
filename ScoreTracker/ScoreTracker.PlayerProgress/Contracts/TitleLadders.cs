using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

public enum TitleLadderAvailability
{
    Available,

    NotYetBuilt,

    NeverExisted
}

public static class TitleLadders
{
    public static TitleLadderAvailability For(MixEnum mix)
    {
        return mix switch
        {
            MixEnum.XX or MixEnum.Phoenix or MixEnum.Phoenix2 or MixEnum.Rise or MixEnum.RiseArcade =>
                TitleLadderAvailability.Available,
            MixEnum.Prime2 => TitleLadderAvailability.NotYetBuilt,
            _ => TitleLadderAvailability.NeverExisted
        };
    }

    public static bool HasLadder(MixEnum mix)
    {
        return For(mix) == TitleLadderAvailability.Available;
    }
}
