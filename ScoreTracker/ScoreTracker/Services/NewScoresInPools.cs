using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;

namespace ScoreTracker.Web.Services;

public static class NewScoresInPools
{
    public static PumbilityPageRecord With(this PumbilityPageRecord page, RecordedPhoenixScore best)
    {
        return page with
        {
            Pool = page.Pool.With(best),
            WaitingRoom = page.WaitingRoom.With(best),
            Targets = page.Targets.Select(target => target.ChartId == best.ChartId
                ? target with { Current = best.Score, CurrentIsBroken = best.IsBroken }
                : target).ToArray()
        };
    }

    public static HardmodePageRecord With(this HardmodePageRecord page, RecordedPhoenixScore best)
    {
        return page with { Pool = page.Pool.With(best), ScoredOutsidePool = page.ScoredOutsidePool.With(best) };
    }

    public static PumbilityPeersPageRecord With(this PumbilityPeersPageRecord peers, RecordedPhoenixScore best)
    {
        return peers with
        {
            Entries = peers.Entries.Select(WithTheirs).ToArray(),
            Unheld = peers.Unheld?.Select(WithTheirs).ToArray(),
            YoursAlone = peers.YoursAlone.Select(entry => entry.ChartId == best.ChartId && best.Score is { } score
                ? entry with { Score = score, Plate = best.Plate }
                : entry).ToArray()
        };

        PeerPoolEntry WithTheirs(PeerPoolEntry entry)
        {
            return entry.ChartId == best.ChartId
                ? entry with { MyScore = best.IsBroken ? null : best.Score, MyPlate = best.Plate, MyPercentile = null }
                : entry;
        }
    }

    private static IReadOnlyList<PoolEntry> With(this IReadOnlyList<PoolEntry> entries, RecordedPhoenixScore best)
    {
        return entries.Select(entry => entry.ChartId == best.ChartId && best.Score is { } score
            ? entry with { Score = score, Plate = best.Plate, IsBroken = best.IsBroken, RecordedDate = best.RecordedDate }
            : entry).ToArray();
    }
}
