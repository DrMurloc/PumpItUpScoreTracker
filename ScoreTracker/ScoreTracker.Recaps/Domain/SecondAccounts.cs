using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal static class SecondAccounts
{
    private const int SharedPlaysOfOneCard = 10;

    public static IReadOnlyDictionary<Guid, Guid> Among(IReadOnlyDictionary<Guid, PlayerScores> everybody)
    {
        var players = everybody.Where(p => p.Value.Mixes.ContainsKey(MixEnum.Phoenix2))
            .ToDictionary(p => p.Key, p => p.Value.Mixes[MixEnum.Phoenix2]);
        var shared = players
            .SelectMany(player => player.Value.DatedPlays.Where(play => !play.IsAPerfectGame)
                .Select(play => (UserId: player.Key, Play: play)))
            .GroupBy(held => (held.Play.Chart.Id, held.Play.At.UtcTicks, held.Play.Score))
            .SelectMany(run => PairsOf(run.OrderBy(held => held.UserId).ToArray()))
            .CountBy(pair => pair);

        return shared.Where(pair => pair.Value >= SharedPlaysOfOneCard)
            .Select(pair => players[pair.Key.One].Plays.Count <= players[pair.Key.Other].Plays.Count
                ? (Second: pair.Key.One, First: pair.Key.Other)
                : (Second: pair.Key.Other, First: pair.Key.One))
            .GroupBy(pair => pair.Second, pair => pair.First)
            .ToDictionary(second => second.Key, second => second.MaxBy(first => players[first].Plays.Count));
    }

    private static IEnumerable<(Guid One, Guid Other)> PairsOf(IReadOnlyList<(Guid UserId, RecapPlay Play)> held)
    {
        for (var i = 0; i < held.Count; i++)
            for (var j = i + 1; j < held.Count; j++)
                if (AreTheSame(held[i].Play, held[j].Play))
                    yield return (held[i].UserId, held[j].UserId);
    }

    private static bool AreTheSame(RecapPlay one, RecapPlay other)
    {
        return one.Judgements?.Perfects == other.Judgements?.Perfects
               || (one.Score != null && (one.Judgements == null || other.Judgements == null));
    }
}
