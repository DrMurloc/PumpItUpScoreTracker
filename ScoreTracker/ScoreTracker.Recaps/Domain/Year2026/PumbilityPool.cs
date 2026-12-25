using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class PumbilityPool
{
    private const int Size = 50;

    private static readonly ScoringConfiguration Pumbility =
        ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    public static IReadOnlyList<PoolPlay> PlaysOnceItIsFull(PlayerOnMix player)
    {
        var worthOfACharts = new Dictionary<Guid, double>();
        var worths = new List<double>();
        var plays = new List<PoolPlay>();
        foreach (var play in player.Plays.Where(play => !play.IsWalkOff))
        {
            if (worths.Count >= Size)
                plays.Add(new PoolPlay(
                    Pumbility.GetScore(play.Chart, RecapPlay.PerfectScore, PhoenixPlate.PerfectGame, false) > worths[^Size],
                    worthOfACharts.TryGetValue(play.Chart.Id, out var own) && own >= worths[^Size]));
            if (play.IsBroken || play.Score is not { } score) continue;

            var worth = Pumbility.GetScore(play.Chart, score, play.Plate ?? PhoenixPlate.RoughGame, false);
            var before = worthOfACharts.GetValueOrDefault(play.Chart.Id);
            if (worth <= before) continue;

            if (before > 0) worths.RemoveAt(worths.BinarySearch(before));
            var place = worths.BinarySearch(worth);
            worths.Insert(place < 0 ? ~place : place, worth);
            worthOfACharts[play.Chart.Id] = worth;
        }

        return plays;
    }
}

internal readonly record struct PoolPlay(bool CouldRaiseIt, bool IsOnOneOfItsCharts);
