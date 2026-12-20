using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public static class ScoreBatchPolicy
{
    public static readonly TimeSpan HoldWindow = TimeSpan.FromMinutes(2);

    public static readonly TimeSpan DrainBuffer = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan WorkExpectedWithin = HoldWindow + DrainBuffer + TimeSpan.FromMinutes(2);

    private static readonly TimeSpan SweepTick = TimeSpan.FromMinutes(5);

    public static TimeSpan SittingQuietWindow(MixEnum mix)
    {
        return MixProfiles.For(mix).SittingWindow;
    }

    public static TimeSpan SittingOverdueAfter(MixEnum mix)
    {
        return SittingQuietWindow(mix) + SweepTick;
    }

    public static readonly TimeSpan SittingCardCutoff = TimeSpan.FromDays(1);
}
