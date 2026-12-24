using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class PumbilityPool
{
    private const int Size = 50;
    private const int PerfectScore = 1_000_000;

    private static readonly ScoringConfiguration Pumbility =
        ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    public static IReadOnlyList<bool> CouldBeRaisedOnceItIsFull(PlayerOnMix player)
    {
        var worthOfACharts = new Dictionary<Guid, double>();
        var worths = new List<double>();
        var could = new List<bool>();
        foreach (var play in player.Plays.Where(play => !play.IsWalkOff))
        {
            if (worths.Count >= Size)
                could.Add(Pumbility.GetScore(play.Chart, PerfectScore, PhoenixPlate.PerfectGame, false)
                          > worths[^Size]);
            if (play.IsBroken || play.Score is not { } score) continue;

            var worth = Pumbility.GetScore(play.Chart, score, play.Plate ?? PhoenixPlate.RoughGame, false);
            var before = worthOfACharts.GetValueOrDefault(play.Chart.Id);
            if (worth <= before) continue;

            if (before > 0) worths.RemoveAt(worths.BinarySearch(before));
            var place = worths.BinarySearch(worth);
            worths.Insert(place < 0 ? ~place : place, worth);
            worthOfACharts[play.Chart.Id] = worth;
        }

        return could;
    }
}
