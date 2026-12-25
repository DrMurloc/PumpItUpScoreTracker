using ScoreTracker.Recaps.Domain.Year2026;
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

    public static Guid? FirstAccountOf(Guid player, PlayerScores scores, FinishedTogether everybodys)
    {
        return (scores.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.DatedPlays ?? Array.Empty<RecapPlay>())
            .Where(play => !play.IsAPerfectGame)
            .SelectMany(play => everybodys.OthersAtTheSameMoment(player, play)
                .Where(other => other.At == play.At.UtcTicks && other.ChartId == play.Chart.Id && other.Score == play.Score
                    && AreTheSame(play.Score, play.Judgements?.Perfects, other.Perfects))
                .Select(other => other.Person))
            .CountBy(person => person).Where(shared => shared.Value >= SharedPlaysOfOneCard)
            .OrderByDescending(shared => shared.Value).Select(shared => (Guid?)shared.Key).FirstOrDefault();
    }

    private static IEnumerable<(Guid One, Guid Other)> PairsOf(IReadOnlyList<(Guid UserId, RecapPlay Play)> held)
    {
        for (var i = 0; i < held.Count; i++)
            for (var j = i + 1; j < held.Count; j++)
                if (AreTheSame(held[i].Play.Score, held[i].Play.Judgements?.Perfects, held[j].Play.Judgements?.Perfects))
                    yield return (held[i].UserId, held[j].UserId);
    }

    private static bool AreTheSame(int? score, int? perfects, int? othersPerfects)
    {
        return perfects == othersPerfects || (score != null && (perfects == null || othersPerfects == null));
    }
}
