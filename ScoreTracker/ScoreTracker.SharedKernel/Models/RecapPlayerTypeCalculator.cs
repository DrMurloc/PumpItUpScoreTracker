using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class RecapPlayerTypeCalculator
{
    public const int MinimumScores = 10;

    private static readonly int[] PhoenixFloors = { 950_000, 970_000, 980_000, 995_000 };

    private static readonly int[] Phoenix2Floors = { 970_000, 975_000, 980_000, 985_000 };

    private static int[] FloorsFor(MixEnum mix)
    {
        return mix == MixEnum.Phoenix2 ? Phoenix2Floors : PhoenixFloors;
    }

    public static RecapPlayerType? Calculate(IReadOnlyCollection<PhoenixScore> topPumbilityScores, MixEnum mix)
    {
        if (topPumbilityScores.Count < MinimumScores) return null;

        return FromAverage(topPumbilityScores.Average(s => (int)s), mix);
    }

    public static RecapPlayerType FromAverage(double average, MixEnum mix)
    {
        var floors = FloorsFor(mix);
        if (average >= floors[3]) return RecapPlayerType.Perfectionist;
        if (average >= floors[2]) return RecapPlayerType.Competitive;
        if (average >= floors[1]) return RecapPlayerType.BalancedPlayer;
        if (average >= floors[0]) return RecapPlayerType.PassRefiner;
        return RecapPlayerType.PassPusher;
    }

    public static int? FloorFor(RecapPlayerType type, MixEnum mix)
    {
        return type == RecapPlayerType.PassPusher ? null : FloorsFor(mix)[(int)type - 1];
    }
}
