using ScoreTracker.Domain.Models;
using ScoreTracker.Rivals.Contracts;

namespace ScoreTracker.Rivals.Domain;

internal static class PeerCounter
{
    public static IReadOnlyList<PeerCrowd> Count(IReadOnlyList<IReadOnlySet<PeerVoice>> sources)
    {
        return Crowds(sources).Select(crowd => new PeerCrowd(crowd.In, crowd.Players.Count)).ToArray();
    }

    public static IReadOnlyList<PeerCrowdOnChart> Count(IReadOnlyList<IReadOnlySet<PeerVoice>> sources, int myScore,
        IReadOnlyDictionary<PeerVoice, PeerStandingCalculator.PeerPass> passes, IReadOnlySet<PeerVoice> broken)
    {
        return Crowds(sources).Select(crowd =>
        {
            var theirs = crowd.Players.Where(passes.ContainsKey).Select(player => passes[player]).ToArray();
            var steps = new int[PeersOnChart.Steps];
            foreach (var pass in theirs) steps[PeersOnChart.StepOf(pass.Score)]++;
            return new PeerCrowdOnChart(crowd.In, crowd.Players.Count,
                crowd.Players.Count(player => broken.Contains(player) && !passes.ContainsKey(player)),
                theirs.Count(pass => pass.Score > myScore),
                theirs.Count(pass => pass.Score == PeerStandingCalculator.PerfectGame),
                theirs.Count(pass => pass.FromOfficialBoard), steps);
        }).ToArray();
    }

    private static IEnumerable<(IReadOnlyList<int> In, IReadOnlyList<PeerVoice> Players)> Crowds(
        IReadOnlyList<IReadOnlySet<PeerVoice>> sources)
    {
        return sources.SelectMany((players, at) => players.Select(player => (Player: player, At: at)))
            .GroupBy(each => each.Player, each => each.At)
            .GroupBy(player => string.Join(',', player), player => (In: player.ToArray(), Player: player.Key))
            .Select(crowd => ((IReadOnlyList<int>)crowd.First().In,
                (IReadOnlyList<PeerVoice>)crowd.Select(each => each.Player).ToArray()));
    }
}
