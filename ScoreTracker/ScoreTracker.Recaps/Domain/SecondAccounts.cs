using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal static class SecondAccounts
{
    private const int SharedPlaysOfOneCard = 5;

    public static IReadOnlyDictionary<Guid, Guid> Among(IReadOnlyDictionary<Guid, PlayerScores> everybody)
    {
        var players = everybody.Where(p => p.Value.Mixes.ContainsKey(MixEnum.Phoenix2))
            .ToDictionary(p => p.Key, p => p.Value.Mixes[MixEnum.Phoenix2]);
        var shared = players
            .SelectMany(player => player.Value.DatedPlays.Select(play => (UserId: player.Key,
                Run: (play.Chart.Id, play.At.UtcTicks, play.Score, play.Judgements?.Perfects))))
            .GroupBy(play => play.Run, play => play.UserId)
            .SelectMany(run => PairsOf(run.Order().ToArray()))
            .CountBy(pair => pair);

        return shared.Where(pair => pair.Value >= SharedPlaysOfOneCard)
            .Select(pair => players[pair.Key.One].Plays.Count <= players[pair.Key.Other].Plays.Count
                ? (Second: pair.Key.One, First: pair.Key.Other)
                : (Second: pair.Key.Other, First: pair.Key.One))
            .GroupBy(pair => pair.Second, pair => pair.First)
            .ToDictionary(second => second.Key, second => second.MaxBy(first => players[first].Plays.Count));
    }

    private static IEnumerable<(Guid One, Guid Other)> PairsOf(IReadOnlyList<Guid> accounts)
    {
        for (var i = 0; i < accounts.Count; i++)
            for (var j = i + 1; j < accounts.Count; j++)
                yield return (accounts[i], accounts[j]);
    }
}
