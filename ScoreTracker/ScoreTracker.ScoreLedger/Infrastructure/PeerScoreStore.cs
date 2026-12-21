using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class PeerScoreStore
{
    private static readonly TimeSpan Backstop = TimeSpan.FromHours(12);

    private static readonly TimeSpan IdentityTtl = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan ChartsTtl = TimeSpan.FromHours(1);

    private const int PlayersPerRead = 2000;

    private readonly Dictionary<MixEnum, (IReadOnlyDictionary<Guid, Chart> Charts, DateTimeOffset ReadAt)>
        _charts = new();

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly Dictionary<MixEnum, Loaded> _mixes = new();
    private Dictionary<Guid, Player> _identity = new();
    private DateTimeOffset _identityAt = DateTimeOffset.MinValue;

    private IReadOnlySet<Guid> _identityAbsent = new HashSet<Guid>();

    public PeerScoreStore(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<UserPhoenixScore>> OnCharts(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        IReadOnlyCollection<Guid> chartIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0 || chartIds.Count == 0) return Array.Empty<UserPhoenixScore>();
        var wanted = chartIds as IReadOnlySet<Guid> ?? chartIds.ToHashSet();
        return await Read(mix, userIds, rows => (0, rows.Length), row => wanted.Contains(row.ChartId),
            cancellationToken);
    }

    public async Task<IReadOnlyList<UserPhoenixScore>> InLevelRange(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, ChartType chartType, int minimumLevel, int maximumLevel,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0 || minimumLevel > maximumLevel) return Array.Empty<UserPhoenixScore>();
        var from = Ordering(chartType, minimumLevel);
        var through = Ordering(chartType, maximumLevel);
        return await Read(mix, userIds, rows => Span(rows, from, through), row => !row.IsGhost, cancellationToken);
    }

    private static int Ordering(ChartType type, int level)
    {
        return ((int)type << 8) | (level & 0xFF);
    }

    private static int Ordering(Row row)
    {
        return Ordering(row.Type, row.Level);
    }

    private static (int Start, int End) Span(Row[] rows, int from, int through)
    {
        var start = LowerBound(rows, from);
        var end = LowerBound(rows, through + 1);
        return (start, end);
    }

    private static int LowerBound(Row[] rows, int key)
    {
        int low = 0, high = rows.Length;
        while (low < high)
        {
            var middle = (low + high) >> 1;
            if (Ordering(rows[middle]) < key) low = middle + 1;
            else high = middle;
        }

        return low;
    }

    public void Evict(Guid userId, MixEnum? mix)
    {
        lock (_mixes)
        {
            foreach (var (key, loaded) in _mixes)
                if (mix == null || key == mix)
                    loaded.Drop(userId);
        }
    }

    public async Task Warm(MixEnum mix, CancellationToken cancellationToken)
    {
        var loaded = Mix(mix);
        var startedAt = DateTimeOffset.UtcNow;
        var fetched = await Fetch(mix, null, cancellationToken);
        loaded.Put(fetched.Keys.ToArray(), fetched, startedAt);
    }

    private async Task<IReadOnlyList<UserPhoenixScore>> Read(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        Func<Row[], (int Start, int End)> span, Func<Row, bool>? keep, CancellationToken cancellationToken)
    {
        var loaded = Mix(mix);
        var missing = userIds.Distinct().Where(id => !loaded.Holds(id)).ToArray();
        IReadOnlyDictionary<Guid, Row[]>? declined = null;
        if (missing.Length > 0)
        {
            var startedAt = DateTimeOffset.UtcNow;
            declined = loaded.Put(missing, await Fetch(mix, missing, cancellationToken), startedAt);
        }

        var identity = await Identity(userIds, cancellationToken);
        return loaded.Read(userIds, identity, span, keep, declined);
    }

    private Loaded Mix(MixEnum mix)
    {
        lock (_mixes)
        {
            if (!_mixes.TryGetValue(mix, out var loaded)) _mixes[mix] = loaded = new Loaded();
            return loaded;
        }
    }

    private async Task<IReadOnlyDictionary<Guid, Player>> Identity(IReadOnlyCollection<Guid> needed,
        CancellationToken cancellationToken)
    {
        var known = _identity;
        var fresh = DateTimeOffset.UtcNow - _identityAt < IdentityTtl;
        if (fresh && needed.All(id => known.ContainsKey(id) || _identityAbsent.Contains(id))) return known;

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.User
            .Select(u => new { u.Id, u.Name, u.IsPublic })
            .ToArrayAsync(cancellationToken);
        var built = rows.ToDictionary(u => u.Id, u => new Player(Name.From(u.Name), u.IsPublic));
        _identity = built;
        _identityAbsent = needed.Where(id => !built.ContainsKey(id)).ToHashSet();
        _identityAt = DateTimeOffset.UtcNow;
        return built;
    }

    private async Task<Dictionary<Guid, List<Row>>> Fetch(MixEnum mix, IReadOnlyCollection<Guid>? userIds,
        CancellationToken cancellationToken)
    {
        var fetched = new Dictionary<Guid, List<Row>>();
        var ids = userIds?.Distinct().ToArray();
        if (ids is { Length: 0 }) return fetched;

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var charts = await Charts(mix, database, cancellationToken);

        await database.Database.OpenConnectionAsync(cancellationToken);

        var plates = new Dictionary<string, PhoenixPlate?>(StringComparer.Ordinal);

        if (ids == null)
        {
            await ReadInto(null);
        }
        else
        {
            foreach (var named in ids.Chunk(PlayersPerRead)) await ReadInto(named);
        }

        return fetched;

        async Task ReadInto(Guid[]? named)
        {
            await using var command = database.Database.GetDbConnection().CreateCommand();
            command.CommandTimeout = 180;
            Add(command, "@mix", MixIds.For(mix));
            if (named == null)
            {
                command.CommandText = """
                                      SELECT pr.UserId, pr.ChartId, pr.Score, pr.Plate, pr.RecordedDate
                                      FROM scores.ChartMix cm
                                      JOIN scores.Chart c ON cm.ChartId = c.Id
                                      JOIN scores.PhoenixRecord pr ON c.Id = pr.ChartId
                                      WHERE cm.MixId = @mix AND pr.MixId = @mix AND pr.SeasonId = 0
                                        AND pr.Score IS NOT NULL AND pr.IsBroken = 0
                                      """;
            }
            else
            {
                var names = new string[named.Length];
                for (var i = 0; i < named.Length; i++)
                {
                    names[i] = $"@u{i}";
                    Add(command, names[i], named[i]);
                }

                command.CommandText = $"""
                                       SELECT pr.UserId, pr.ChartId, pr.Score, pr.Plate, pr.RecordedDate
                                       FROM scores.PhoenixRecord pr
                                       WHERE pr.MixId = @mix AND pr.SeasonId = 0 AND pr.Score IS NOT NULL AND pr.IsBroken = 0
                                         AND pr.UserId IN ({string.Join(", ", names)})
                                       """;
            }

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var chartId = reader.GetGuid(1);
                if (!charts.TryGetValue(chartId, out var chart)) continue;

                var userId = reader.GetGuid(0);
                if (!fetched.TryGetValue(userId, out var rows)) fetched[userId] = rows = new List<Row>();

                var plateText = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
                if (!plates.TryGetValue(plateText, out var plate))
                    plates[plateText] = plate = PhoenixPlateHelperMethods.TryParse(plateText);

                rows.Add(new Row(chartId, reader.GetInt32(2),
                    reader.GetFieldValue<DateTimeOffset>(4).UtcTicks, chart.Level, chart.IsGhost, plate, chart.Type));
            }
        }
    }

    private async Task<IReadOnlyDictionary<Guid, Chart>> Charts(MixEnum mix, ChartAttemptDbContext database,
        CancellationToken cancellationToken)
    {
        lock (_charts)
        {
            if (_charts.TryGetValue(mix, out var known) && DateTimeOffset.UtcNow - known.ReadAt < ChartsTtl)
                return known.Charts;
        }

        var mixId = MixIds.For(mix);
        var rows = await (from c in database.Chart
            join cm in database.ChartMix.Where(m => m.MixId == mixId) on c.Id equals cm.ChartId into levels
            from level in levels.DefaultIfEmpty()
            select new { c.Id, Level = (int?)level.Level, IsGhost = (bool?)level.IsGhost, c.Type })
            .ToArrayAsync(cancellationToken);

        var built = (IReadOnlyDictionary<Guid, Chart>)rows.ToDictionary(r => r.Id,
            r => new Chart((short)(r.Level ?? 0), r.IsGhost ?? false, Enum.Parse<ChartType>(r.Type)));
        lock (_charts)
        {
            _charts[mix] = (built, DateTimeOffset.UtcNow);
        }

        return built;
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private readonly record struct Row(Guid ChartId, int Score, long RecordedTicks, short Level, bool IsGhost,
        PhoenixPlate? Plate, ChartType Type);

    private readonly record struct Player(Name Name, bool IsPublic);

    private readonly record struct Chart(short Level, bool IsGhost, ChartType Type);

    private readonly record struct Slice(Row[] Rows, DateTimeOffset LoadedAt);

    private sealed class Loaded
    {
        private static readonly Row[] None = Array.Empty<Row>();

        private readonly Dictionary<Guid, DateTimeOffset> _evictedAt = new();

        private readonly Dictionary<Guid, Slice> _players = new();

        public bool Holds(Guid userId)
        {
            lock (_players)
                return _players.TryGetValue(userId, out var slice)
                       && DateTimeOffset.UtcNow - slice.LoadedAt <= Backstop;
        }

        public void Drop(Guid userId)
        {
            lock (_players)
            {
                _players.Remove(userId);
                _evictedAt[userId] = DateTimeOffset.UtcNow;
            }
        }

        public IReadOnlyDictionary<Guid, Row[]> Put(IReadOnlyCollection<Guid> requested,
            Dictionary<Guid, List<Row>> fetched, DateTimeOffset startedAt)
        {
            var loadedAt = DateTimeOffset.UtcNow;
            var declined = new Dictionary<Guid, Row[]>();
            lock (_players)
            {
                foreach (var userId in requested)
                {
                    var rows = fetched.TryGetValue(userId, out var found) ? Sorted(found) : None;
                    if (_evictedAt.TryGetValue(userId, out var evicted) && evicted > startedAt)
                    {
                        declined[userId] = rows;
                        continue;
                    }

                    _evictedAt.Remove(userId);
                    _players[userId] = new Slice(rows, loadedAt);
                }
            }

            return declined;
        }

        private static Row[] Sorted(List<Row> rows)
        {
            var array = rows.ToArray();
            Array.Sort(array, (a, b) => Ordering(a).CompareTo(Ordering(b)));
            return array;
        }

        public IReadOnlyList<UserPhoenixScore> Read(IReadOnlyCollection<Guid> userIds,
            IReadOnlyDictionary<Guid, Player> identity, Func<Row[], (int Start, int End)> span,
            Func<Row, bool>? keep, IReadOnlyDictionary<Guid, Row[]>? alsoServe = null)
        {
            var held = new List<(Guid UserId, Row[] Rows)>();
            lock (_players)
            {
                foreach (var userId in userIds.Distinct())
                    if (_players.TryGetValue(userId, out var slice)) held.Add((userId, slice.Rows));
                    else if (alsoServe != null && alsoServe.TryGetValue(userId, out var declined))
                        held.Add((userId, declined));
            }

            var result = new List<UserPhoenixScore>();
            foreach (var (userId, rows) in held)
            {
                var player = identity.TryGetValue(userId, out var known) ? known : new Player(Anonymous, false);
                var (start, end) = span(rows);
                for (var i = start; i < end; i++)
                {
                    var row = rows[i];
                    if (keep != null && !keep(row)) continue;
                    result.Add(new UserPhoenixScore(userId, row.ChartId,
                        player.IsPublic ? player.Name : Anonymous, PhoenixScore.From(row.Score), row.Plate,
                        false, player.IsPublic, new DateTimeOffset(row.RecordedTicks, TimeSpan.Zero)));
                }
            }

            return result;
        }

        private static readonly Name Anonymous = Name.From("Anonymous");
    }
}
