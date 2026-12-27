using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Domain;

internal static class CommunityBoard
{
    public static IReadOnlyList<PumbilityPool> WithAWeekAgo(MixEnum mix)
    {
        if (mix.UsesPhoenix2Pumbility())
            return [PumbilityPool.Total, PumbilityPool.Singles, PumbilityPool.Doubles];
        return mix.HasPumbility() ? [PumbilityPool.Total] : [];
    }

    public static IReadOnlyList<RankedAWeekAgoRecord> Rank(PumbilityPool pool, IEnumerable<PlayerStatsRecord> members,
        Func<Guid, PumbilityRise> riseInAWeek)
    {
        var now = InOrder(pool, members)
            .Select((stats, at) =>
            {
                var rose = Of(pool, riseInAWeek(stats.UserId));
                return (stats.UserId, Place: at + 1, Rose: rose, Before: Of(pool, stats) - rose);
            })
            .ToArray();
        var before = now.OrderByDescending(row => row.Before).ThenBy(row => row.Place)
            .Select((row, at) => (row.UserId, Place: at + 1))
            .ToDictionary(row => row.UserId, row => row.Place);
        return now.Select(row => new RankedAWeekAgoRecord(row.UserId, row.Place, before[row.UserId], row.Rose)).ToArray();
    }

    public static BoardPlaceRecord? PlaceOf(Guid reader, IEnumerable<PlayerStatsRecord> members)
    {
        var board = InOrder(PumbilityPool.Total, members).ToArray();
        var at = Array.FindIndex(board, stats => stats.UserId == reader);
        return at < 0 ? null : new BoardPlaceRecord(at + 1, board.Length);
    }

    private static IEnumerable<PlayerStatsRecord> InOrder(PumbilityPool pool, IEnumerable<PlayerStatsRecord> members)
    {
        return members.Where(stats => stats.ClearCount > 0 || stats.SkillRating >= 1 || stats.TotalRating >= 1)
            .OrderByDescending(stats => Of(pool, stats))
            .ThenBy(stats => stats.UserId);
    }

    private static double Of(PumbilityPool pool, PlayerStatsRecord stats)
    {
        return pool switch
        {
            PumbilityPool.Singles => stats.SinglesRating,
            PumbilityPool.Doubles => stats.DoublesRating,
            _ => stats.SkillRating
        };
    }

    private static double Of(PumbilityPool pool, PumbilityRise rise)
    {
        return pool switch
        {
            PumbilityPool.Singles => rise.Singles,
            PumbilityPool.Doubles => rise.Doubles,
            _ => rise.Total
        };
    }
}
