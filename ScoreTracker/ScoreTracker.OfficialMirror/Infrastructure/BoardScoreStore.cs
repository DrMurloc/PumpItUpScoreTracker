using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class BoardScoreStore
{
    private const int WeeksHeld = 2;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<(MixEnum Mix, int SnapshotId), Loaded> _sets = new();
    private readonly IOfficialSnapshotRepository _snapshots;

    public BoardScoreStore(IOfficialSnapshotRepository snapshots)
    {
        _snapshots = snapshots;
    }

    public async Task<IReadOnlyList<PlayerChartScoreRow>> InLevelRange(MixEnum mix, int snapshotId,
        ChartType chartType, IReadOnlyCollection<int> playerIds, int minimumLevel, int maximumLevel,
        CancellationToken cancellationToken)
    {
        if (playerIds.Count == 0 || minimumLevel > maximumLevel) return Array.Empty<PlayerChartScoreRow>();
        var set = await Week(mix, snapshotId, cancellationToken);
        return set.Read(playerIds,
            row => row.Type == chartType && row.Level >= minimumLevel && row.Level <= maximumLevel);
    }

    public async Task<IReadOnlyList<PlayerChartScoreRow>> OnCharts(MixEnum mix, int snapshotId,
        IReadOnlyCollection<int> playerIds, IReadOnlyCollection<Guid> chartIds,
        CancellationToken cancellationToken)
    {
        if (playerIds.Count == 0 || chartIds.Count == 0) return Array.Empty<PlayerChartScoreRow>();
        var wanted = chartIds as IReadOnlySet<Guid> ?? chartIds.ToHashSet();
        var set = await Week(mix, snapshotId, cancellationToken);
        return set.Read(playerIds, row => wanted.Contains(row.ChartId));
    }

    public async Task Warm(MixEnum mix, CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest != null) await Week(mix, latest.Id, cancellationToken);
    }

    private async Task<Loaded> Week(MixEnum mix, int snapshotId, CancellationToken cancellationToken)
    {
        lock (_sets)
        {
            if (_sets.TryGetValue((mix, snapshotId), out var have)) return have;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            lock (_sets)
            {
                if (_sets.TryGetValue((mix, snapshotId), out var have)) return have;
            }

            var built = await Build(snapshotId, cancellationToken);
            lock (_sets)
            {
                _sets[(mix, snapshotId)] = built;
                foreach (var older in _sets.Keys.Where(key => key.Mix == mix)
                             .OrderByDescending(key => key.SnapshotId).Skip(WeeksHeld).ToArray())
                    _sets.Remove(older);
            }

            return built;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Loaded> Build(int snapshotId, CancellationToken cancellationToken)
    {
        var rows = await _snapshots.GetChartScoresIn(snapshotId, PlacementScope.OfficialOnly, cancellationToken);
        return Loaded.From(snapshotId, rows
            .Select(r => new Row(r.PlayerId, r.ChartId, r.Level, r.Score, r.Type))
            .ToArray());
    }

    private readonly record struct Row(int PlayerId, Guid ChartId, int Level, int Score, ChartType Type);

    private sealed class Loaded
    {
        private readonly Dictionary<int, (int Start, int Count)> _byPlayer;
        private readonly Row[] _rows;

        private Loaded(int snapshotId, Row[] rows, Dictionary<int, (int, int)> byPlayer)
        {
            SnapshotId = snapshotId;
            _rows = rows;
            _byPlayer = byPlayer;
        }

        public int SnapshotId { get; }

        public static Loaded From(int snapshotId, Row[] rows)
        {
            Array.Sort(rows, (a, b) => a.PlayerId.CompareTo(b.PlayerId));
            var index = new Dictionary<int, (int, int)>();
            var start = 0;
            for (var i = 1; i <= rows.Length; i++)
                if (i == rows.Length || rows[i].PlayerId != rows[start].PlayerId)
                {
                    index[rows[start].PlayerId] = (start, i - start);
                    start = i;
                }

            return new Loaded(snapshotId, rows, index);
        }

        public IReadOnlyList<PlayerChartScoreRow> Read(IReadOnlyCollection<int> playerIds, Func<Row, bool> keep)
        {
            var result = new List<PlayerChartScoreRow>();
            foreach (var playerId in playerIds.Distinct())
            {
                if (!_byPlayer.TryGetValue(playerId, out var range)) continue;
                for (var i = range.Start; i < range.Start + range.Count; i++)
                {
                    var row = _rows[i];
                    if (keep(row))
                        result.Add(new PlayerChartScoreRow(row.PlayerId, row.ChartId, row.Level, row.Score));
                }
            }

            return result;
        }
    }
}
