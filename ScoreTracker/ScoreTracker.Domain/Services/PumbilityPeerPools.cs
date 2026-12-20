using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public static class PumbilityPeerPools
{
    public const int PoolSize = PeerGroup.PumbilityPoolSize;

    public const int MinimumScored = PeerEstimator.Phoenix2MinimumPeers;

    public const double RarityReach = 0.5;

    public static IReadOnlyList<int> LevelsInReach(PeerPoolSummary summary, IReadOnlyDictionary<Guid, Chart> charts)
    {
        var holding = summary.Pools.Values.Where(pool => pool.Count > 0).ToArray();
        if (holding.Length == 0) return Array.Empty<int>();

        var reach = new Dictionary<int, int>();
        foreach (var pool in holding)
        foreach (var level in pool.Where(charts.ContainsKey).Select(id => (int)charts[id].Level).Distinct())
            reach[level] = reach.GetValueOrDefault(level) + 1;

        return reach.Where(kv => kv.Value >= RarityReach * holding.Length)
            .Select(kv => kv.Key)
            .OrderBy(level => level)
            .ToArray();
    }

    public static PeerPoolSummary Build(IEnumerable<UserPhoenixScore> records, IReadOnlySet<PeerVoice> peers,
        IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
        IEnumerable<BoardPeerScore>? boardScores = null,
        IReadOnlyDictionary<PeerVoice, double>? boardTotals = null)
    {
        var scores = new Dictionary<Guid, List<int>>();
        var byPeer = Price(records, peers, charts, scoring, boardScores, (chartId, score) =>
        {
            if (!scores.TryGetValue(chartId, out var voices)) scores[chartId] = voices = new List<int>();
            voices.Add(score);
        });

        var pools = new Dictionary<PeerVoice, IReadOnlySet<Guid>>();
        var averages = new Dictionary<PeerVoice, double>();
        var holders = new Dictionary<Guid, int>();
        var points = new Dictionary<Guid, int>();
        foreach (var (peer, priced) in byPeer)
        {
            var pool = Fifty(priced);
            pools[peer] = pool.Select(p => p.ChartId).ToHashSet();
            averages[peer] = pool.Average(p => p.Score);
            for (var slot = 0; slot < pool.Length; slot++)
            {
                holders[pool[slot].ChartId] = holders.GetValueOrDefault(pool[slot].ChartId) + 1;
                points[pool[slot].ChartId] = points.GetValueOrDefault(pool[slot].ChartId) + (PoolSize - slot);
            }
        }

        foreach (var peer in peers) pools.TryAdd(peer, new HashSet<Guid>());

        var summary = new Dictionary<Guid, PeerPoolChart>();
        foreach (var chartId in holders.Keys.Concat(scores.Keys).Distinct())
        {
            var voices = scores.TryGetValue(chartId, out var v) ? v : new List<int>();
            var held = holders.GetValueOrDefault(chartId);
            if (held == 0 && voices.Count < MinimumScored) continue;

            voices.Sort();
            summary[chartId] = new PeerPoolChart(held, points.GetValueOrDefault(chartId), voices.Count, voices);
        }

        return new PeerPoolSummary(peers, pools, summary, boardTotals, averages);
    }

    public static IReadOnlyDictionary<PeerVoice, IReadOnlyList<PoolSlot>> Fifties(
        IEnumerable<UserPhoenixScore> records, IReadOnlySet<PeerVoice> peers,
        IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
        IEnumerable<BoardPeerScore>? boardScores = null)
    {
        var byPeer = Price(records, peers, charts, scoring, boardScores, null);
        return peers.ToDictionary(peer => peer, peer => byPeer.TryGetValue(peer, out var priced)
            ? (IReadOnlyList<PoolSlot>)Fifty(priced).Select(p => new PoolSlot(p.ChartId, p.Rating)).ToArray()
            : Array.Empty<PoolSlot>());
    }

    private static Dictionary<PeerVoice, List<(Guid ChartId, double Rating, int Score)>> Price(
        IEnumerable<UserPhoenixScore> records, IReadOnlySet<PeerVoice> peers,
        IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
        IEnumerable<BoardPeerScore>? boardScores, Action<Guid, int>? scored)
    {
        var byPeer = new Dictionary<PeerVoice, List<(Guid ChartId, double Rating, int Score)>>();
        var all = records
            .Select(r => (Voice: PeerVoice.Account(r.UserId), r.ChartId, Score: (int)r.Score, r.Plate, r.IsBroken))
            .Concat((boardScores ?? Array.Empty<BoardPeerScore>())
                .Select(b => (b.Voice, b.ChartId, b.Score,
                    Plate: (PhoenixPlate?)ScoringConfiguration.ExpectedPlateForScore(PhoenixScore.From(b.Score)),
                    IsBroken: false)));

        foreach (var record in all)
        {
            var voice = record.Voice;
            if (!peers.Contains(voice) || !charts.TryGetValue(record.ChartId, out var chart)) continue;
            scored?.Invoke(record.ChartId, record.Score);

            var rating = scoring.GetScore(chart, PhoenixScore.From(record.Score),
                record.Plate ?? PhoenixPlate.RoughGame, record.IsBroken);
            if (rating <= 0) continue;
            if (!byPeer.TryGetValue(voice, out var priced))
                byPeer[voice] = priced = new List<(Guid, double, int)>();
            priced.Add((record.ChartId, rating, record.Score));
        }

        return byPeer;
    }

    private static (Guid ChartId, double Rating, int Score)[] Fifty(
        IEnumerable<(Guid ChartId, double Rating, int Score)> priced)
    {
        return priced.OrderByDescending(p => p.Rating).ThenBy(p => p.ChartId).Take(PoolSize).ToArray();
    }
}

public readonly record struct PoolSlot(Guid ChartId, double Rating);

public readonly record struct BoardPeerScore(PeerVoice Voice, Guid ChartId, int Score);
