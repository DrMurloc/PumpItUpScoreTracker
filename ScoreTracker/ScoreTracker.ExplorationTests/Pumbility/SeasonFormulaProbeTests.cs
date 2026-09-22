using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ExplorationTests.Catalog;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.Seasons.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.Pumbility;

/// <summary>
///     The season-formula sanity check (docs/design/seasons.md §14, the loop that rides slice 1c —
///     §12.4): every Phoenix 2 player's all-time pool priced under the candidate season formula
///     (D39: the official Phoenix 2 formula with the continuous grade scale on and a Perfect Game
///     half a rung above SSS+) against the official number, on the prod-synced local database. It
///     answers the two questions the ruling asked: how much does the board move — the rank under
///     each formula, how many places moved, the largest move, the rank correlation — and how much
///     of a top pool the SSS+-to-PG band is worth, the "SSS+s become the meta" number the half-rung
///     was chosen to keep small. Beside the chosen 1.505 it prints the same summary for one rung,
///     five and PUMBILITY+'s ten, so the size of the choice can be seen rather than argued.
///     <para>
///         The candidate is built here by hand: the <c>SeasonPumbilityScoring</c> factory is slice
///         1c's, and this probe is the check that runs ahead of it. All-time bests stand in for a
///         season's pool — today's seasonal pools are weeks old, and the question is the formula's
///         shape, not who is ahead this week. Co-ops are left out, as the pools and Completion
///         leave them out. Read-only: it resolves the real ports and SELECTs through them; nothing
///         it prints is a guarantee.
///     </para>
///     <para>
///         Needs a populated database, which CI does not have:
///         <c>dotnet user-secrets set "CatalogProbe:ConnectionString" "..." --project ScoreTracker/ScoreTracker.AppHost</c>
///         (or the <c>SCORETRACKER_CATALOG_CONNECTION</c> environment variable) then
///         <c>dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~SeasonFormulaProbe"</c>.
///     </para>
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class SeasonFormulaProbeTests
{
    private const int PoolSize = 50;
    private const int SssPlusFloor = 995_000;

    /// <summary>The chosen value first (owner, 2026-09-22: "half a rung"), then the sizes it was chosen against.</summary>
    private static readonly (double PerfectGame, string Label)[] Candidates =
    {
        (1.505, "half a rung (D39)"),
        (1.51, "one rung"),
        (1.55, "five rungs"),
        (1.60, "ten rungs, PUMBILITY+'s")
    };

    private readonly ITestOutputHelper _output;

    public SeasonFormulaProbeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [CatalogProbeFact]
    public async Task Season_PUMBILITY_against_the_official_formula_over_every_Phoenix_2_pool()
    {
        await using var services = BuildServices();
        var scores = services.GetRequiredService<IScoreReader>();
        var chartRepository = services.GetRequiredService<IChartRepository>();
        var charts = (await chartRepository.GetCharts(MixEnum.Phoenix2, cancellationToken: CancellationToken.None))
            .ToDictionary(c => c.Id);
        var official = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

        // Every player's all-time Singles and Doubles bests, read once and priced per candidate.
        var pools = new List<(Guid UserId, RecordedPhoenixScore[] Bests)>();
        foreach (var userId in await scores.GetUsersWithRecords(MixEnum.Phoenix2, SeasonId.AllTime,
                     CancellationToken.None))
        {
            var bests = (await scores.GetBestScores(MixEnum.Phoenix2, userId, CancellationToken.None))
                .Where(b => b.Score != null && !b.IsBroken &&
                            charts.ContainsKey(b.ChartId) && charts[b.ChartId].Type != ChartType.CoOp)
                .ToArray();
            if (bests.Length > 0) pools.Add((userId, bests));
        }

        if (pools.Count == 0)
        {
            _output.WriteLine("No Phoenix 2 pools found. Point CatalogProbe:ConnectionString at a populated database.");
            return;
        }

        var chosen = Evaluate(pools, official, SeasonCandidate(Candidates[0].PerfectGame), charts);
        var full = chosen.Where(r => r.Row.Held >= PoolSize).ToArray();

        _output.WriteLine(
            $"Phoenix 2 players with a pool: {pools.Count}; with a full pool of {PoolSize}: {full.Length}. Candidate: Perfect Game {Candidates[0].PerfectGame} ({Candidates[0].Label}).");
        _output.WriteLine("");
        _output.WriteLine("Top of the board under season PUMBILITY (full pools, ranked among full pools):");
        _output.WriteLine("  #season  #official   move   player     official      season      gain   SSS+ share  ext share  PGs  fifty changed");
        foreach (var r in full.OrderBy(r => r.SeasonRank).Take(25))
            _output.WriteLine(
                $"  {r.SeasonRank,7}  {r.OfficialRank,9}  {Move(r),5}   {Short(r.Row.UserId)}  {r.Row.OfficialTotal,10:N2}  {r.Row.SeasonTotal,10:N2}  {r.Row.SeasonTotal - r.Row.OfficialTotal,6:N2}  {r.Row.SssPlusShare,9:P1}  {r.Row.ExtensionShare,8:P2}  {r.Row.PerfectGames,3}  {(r.Row.PoolMoved ? "yes" : "")}");

        _output.WriteLine("");
        _output.WriteLine("Biggest movers (full pools):");
        foreach (var r in full.OrderByDescending(r => Math.Abs(r.SeasonRank - r.OfficialRank)).Take(10))
            _output.WriteLine(
                $"  {Short(r.Row.UserId)}  official #{r.OfficialRank} -> season #{r.SeasonRank} ({Move(r)}), {r.Row.OfficialTotal:N2} -> {r.Row.SeasonTotal:N2}");

        _output.WriteLine("");
        _output.WriteLine("Where the gain comes from, chosen candidate, full pools: mean share of the pool's gain by the grade band the chart sits in");
        foreach (var (band, share) in BandShares(full))
            _output.WriteLine($"  {band,-12} {share,7:P1}");

        _output.WriteLine("");
        _output.WriteLine("Summary per candidate (full pools ranked among full pools; gains over every pool):");
        foreach (var (perfectGame, label) in Candidates)
        {
            var ranked = Evaluate(pools, official, SeasonCandidate(perfectGame), charts);
            var fullRanked = ranked.Where(r => r.Row.Held >= PoolSize).ToArray();
            var n = fullRanked.Length;
            var moved = fullRanked.Count(r => r.SeasonRank != r.OfficialRank);
            var sumD2 = fullRanked.Sum(r => Math.Pow(r.SeasonRank - r.OfficialRank, 2));
            var spearman = n > 1 ? 1 - 6 * sumD2 / (n * ((double)n * n - 1)) : 1;
            var gains = ranked.Where(r => r.Row.OfficialTotal > 0)
                .Select(r => 100 * (r.Row.SeasonTotal - r.Row.OfficialTotal) / r.Row.OfficialTotal)
                .OrderBy(g => g).ToArray();
            _output.WriteLine($"  PG {perfectGame:N3} — {label}");
            _output.WriteLine(
                $"    rank moved: {moved} of {n}; largest move {fullRanked.Max(r => Math.Abs(r.SeasonRank - r.OfficialRank))}; mean |move| {fullRanked.Average(r => Math.Abs(r.SeasonRank - r.OfficialRank)):N2}; Spearman {spearman:N4}");
            _output.WriteLine(
                $"    gain over the official total: median {Median(gains):N2}%, p90 {Percentile(gains, 0.9):N2}%, max {gains.Max():N2}%");
            _output.WriteLine(
                $"    SSS+-or-better share of a full pool: mean {fullRanked.Average(r => r.Row.SssPlusShare):P1}, max {fullRanked.Max(r => r.Row.SssPlusShare):P1}; the extension past SSS+ alone (the meta number): mean {fullRanked.Average(r => r.Row.ExtensionShare):P3}, max {fullRanked.Max(r => r.Row.ExtensionShare):P3}");
            _output.WriteLine(
                $"    full pools with a Perfect Game in them: {fullRanked.Count(r => r.Row.PerfectGames > 0)}; fifties that changed membership: {fullRanked.Count(r => r.Row.PoolMoved)}");

            // The ladders, read as if the season total were the all-time one — seasonal titles do
            // not exist (D18); this is what the same players would gain if they did. Every pool,
            // not only the full ones: a gem is worn on the merged total whatever its size.
            var gemLevelUps = ranked.Where(r => Rung(r.Row.SeasonTotal).Index > Rung(r.Row.OfficialTotal).Index).ToArray();
            var gemTitleUps = gemLevelUps.Count(r => !Equals(Rung(r.Row.SeasonTotal).Gem, Rung(r.Row.OfficialTotal).Gem));
            var singlesUps = ranked.Count(r => Floor(PumbilityPool.Singles, r.Row.SinglesSeason) > Floor(PumbilityPool.Singles, r.Row.SinglesOfficial));
            var doublesUps = ranked.Count(r => Floor(PumbilityPool.Doubles, r.Row.DoublesSeason) > Floor(PumbilityPool.Doubles, r.Row.DoublesOfficial));
            var downs = ranked.Count(r => Rung(r.Row.SeasonTotal).Index < Rung(r.Row.OfficialTotal).Index);
            _output.WriteLine(
                $"    ladders, all {ranked.Length} pools: gem LEVEL up {gemLevelUps.Length} (a whole new gem title for {gemTitleUps} of them); [S] rung up {singlesUps}; [D] rung up {doublesUps}; any rung down {downs}");
            if (perfectGame != Candidates[0].PerfectGame) continue;
            foreach (var r in gemLevelUps.OrderByDescending(r => r.Row.SeasonTotal))
                _output.WriteLine(
                    $"      {Short(r.Row.UserId)}  {r.Row.OfficialTotal,10:N2} -> {r.Row.SeasonTotal,10:N2}   {Label(Rung(r.Row.OfficialTotal))} -> {Label(Rung(r.Row.SeasonTotal))}");
        }
    }

    private static Phoenix2PumbilityLevel Rung(double total)
    {
        return Phoenix2PumbilityLevel.From(total);
    }

    private static double Floor(PumbilityPool pool, double value)
    {
        return PumbilityBand.LevelOf(pool, value)?.Floor ?? -1;
    }

    private static string Label(Phoenix2PumbilityLevel rung)
    {
        if (!rung.IsRanked) return "under BRONZE";
        return rung.Level is { } level ? $"{rung.Gem} LV.{level}" : rung.Gem.ToString()!;
    }

    /// <summary>
    ///     The candidate season formula (docs/design/seasons.md D39), built here because the factory
    ///     is slice 1c's: the official Phoenix 2 configuration with the continuous grade scale on and
    ///     the Perfect Game modifier raised above SSS+'s 1.50. Everything else stays official.
    /// </summary>
    private static ScoringConfiguration SeasonCandidate(double perfectGame)
    {
        var config = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        config.ContinuousLetterGradeScale = true;
        config.PgLetterGradeModifier = perfectGame;
        return config;
    }

    private static RankedRow[] Evaluate(List<(Guid UserId, RecordedPhoenixScore[] Bests)> pools,
        ScoringConfiguration official, ScoringConfiguration season, IReadOnlyDictionary<Guid, Chart> charts)
    {
        var rows = new List<Row>();
        foreach (var (userId, bests) in pools)
        {
            var officialPool = Pool(bests, official, charts);
            var seasonPool = Pool(bests, season, charts);
            var officialByChart = officialPool.ToDictionary(p => p.ChartId, p => p.Price);
            var seasonTotal = seasonPool.Sum(p => p.Price);
            var officialTotal = officialPool.Sum(p => p.Price);
            var topBand = seasonPool.Where(p => p.Score >= SssPlusFloor).ToArray();
            // What the extension past SSS+ is worth: the season price minus the official price of
            // the same chart, over the pool's SSS+-or-better entries. A chart that entered the pool
            // only under the season formula is priced officially on the spot.
            var extension = topBand.Sum(p => p.Price - OfficialPrice(p, officialByChart, official, charts));
            var gainByBand = seasonPool
                .GroupBy(p => Band(p.Score))
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Price - OfficialPrice(p, officialByChart, official, charts)));

            // The typed pools behind the [S] and [D] title ladders: fifty of one type each.
            var singles = bests.Where(b => charts[b.ChartId].Type == ChartType.Single).ToArray();
            var doubles = bests.Where(b => charts[b.ChartId].Type == ChartType.Double).ToArray();

            rows.Add(new Row(userId, seasonPool.Length, officialTotal, seasonTotal,
                seasonTotal > 0 ? topBand.Sum(p => p.Price) / seasonTotal : 0,
                seasonTotal > 0 ? extension / seasonTotal : 0,
                seasonPool.Count(p => p.Score == 1_000_000),
                !officialPool.Select(p => p.ChartId).ToHashSet().SetEquals(seasonPool.Select(p => p.ChartId)),
                gainByBand,
                Pool(singles, official, charts).Sum(p => p.Price), Pool(singles, season, charts).Sum(p => p.Price),
                Pool(doubles, official, charts).Sum(p => p.Price), Pool(doubles, season, charts).Sum(p => p.Price)));
        }

        // Ranks among full pools only — the way every board ranks — and among everyone otherwise.
        var full = rows.Where(r => r.Held >= PoolSize).ToArray();
        var partial = rows.Where(r => r.Held < PoolSize).ToArray();
        return Rank(full).Concat(Rank(partial)).ToArray();
    }

    private static double OfficialPrice(Priced p, IReadOnlyDictionary<Guid, double> officialByChart,
        ScoringConfiguration official, IReadOnlyDictionary<Guid, Chart> charts)
    {
        return officialByChart.TryGetValue(p.ChartId, out var o) ? o : official.GetScore(charts[p.ChartId], p.Score, p.Plate, false);
    }

    private static IEnumerable<(string Band, double Share)> BandShares(RankedRow[] full)
    {
        var bands = new[] { "F-D", "C-B", "A", "A+", "AA", "AA+", "AAA", "AAA+", "S", "S+", "SS", "SS+", "SSS", "SSS+" };
        var withGain = full.Where(r => r.Row.SeasonTotal - r.Row.OfficialTotal > 0).ToArray();
        if (withGain.Length == 0) return bands.Select(b => (b, 0.0));
        return bands.Select(b => (b,
            withGain.Average(r => (r.Row.GainByBand.TryGetValue(b, out var g) ? g : 0) / (r.Row.SeasonTotal - r.Row.OfficialTotal))));
    }

    private static string Band(PhoenixScore score)
    {
        return (int)score switch
        {
            >= 995_000 => "SSS+",
            >= 990_000 => "SSS",
            >= 985_000 => "SS+",
            >= 980_000 => "SS",
            >= 975_000 => "S+",
            >= 970_000 => "S",
            >= 960_000 => "AAA+",
            >= 950_000 => "AAA",
            >= 940_000 => "AA+",
            >= 920_000 => "AA",
            >= 900_000 => "A+",
            >= 800_000 => "A",
            >= 600_000 => "C-B",
            _ => "F-D"
        };
    }

    private static string Move(RankedRow r)
    {
        var d = r.OfficialRank - r.SeasonRank;
        return d == 0 ? "=" : d > 0 ? $"+{d}" : d.ToString();
    }

    private static string Short(Guid id)
    {
        return id.ToString()[..8];
    }

    private static Priced[] Pool(IEnumerable<RecordedPhoenixScore> bests, ScoringConfiguration config,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        return bests
            .Select(b => new Priced(b.ChartId, b.Score!.Value, b.Plate ?? PhoenixPlate.RoughGame,
                config.GetScore(charts[b.ChartId], b.Score!.Value, b.Plate ?? PhoenixPlate.RoughGame, false)))
            .Where(p => p.Price > 0)
            .OrderByDescending(p => p.Price)
            .Take(PoolSize)
            .ToArray();
    }

    private static RankedRow[] Rank(Row[] rows)
    {
        var officialRank = rows.OrderByDescending(r => r.OfficialTotal).Select((r, i) => (r.UserId, Rank: i + 1))
            .ToDictionary(x => x.UserId, x => x.Rank);
        var seasonRank = rows.OrderByDescending(r => r.SeasonTotal).Select((r, i) => (r.UserId, Rank: i + 1))
            .ToDictionary(x => x.UserId, x => x.Rank);
        return rows.Select(r => new RankedRow(r, officialRank[r.UserId], seasonRank[r.UserId])).ToArray();
    }

    private static double Median(double[] sorted)
    {
        if (sorted.Length == 0) return 0;
        var mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    private static double Percentile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0;
        var index = (int)Math.Clamp(Math.Round(p * (sorted.Length - 1)), 0, sorted.Length - 1);
        return sorted[index];
    }

    private sealed record Priced(Guid ChartId, PhoenixScore Score, PhoenixPlate Plate, double Price);

    private sealed record Row(Guid UserId, int Held, double OfficialTotal, double SeasonTotal, double SssPlusShare,
        double ExtensionShare, int PerfectGames, bool PoolMoved, IReadOnlyDictionary<string, double> GainByBand,
        double SinglesOfficial, double SinglesSeason, double DoublesOfficial, double DoublesSeason);

    private sealed record RankedRow(Row Row, int OfficialRank, int SeasonRank);

    /// <summary>The production port graph without the web host, the way the other PUMBILITY probes build it.</summary>
    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o => o.RegisterServicesFromAssemblies(
            typeof(CatalogRegistrationExtensions).Assembly,
            typeof(ChartIntelligenceRegistrationExtensions).Assembly,
            typeof(ScoreLedgerRegistrationExtensions).Assembly,
            typeof(PlayerProgressRegistrationExtensions).Assembly,
            typeof(IdentityRegistrationExtensions).Assembly));
        services.AddInfrastructure(new AzureBlobConfiguration(),
            new SqlConfiguration { ConnectionString = CatalogProbeConfiguration.ConnectionString! },
            new SendGridConfiguration());
        services.AddCatalog();
        services.AddScoreLedger();
        services.AddChartIntelligence();
        services.AddPlayerProgress();
        services.AddOfficialMirror();
        services.AddSeasons();
        services.AddSingleton<IDateTimeOffsetAccessor>(new SystemClock());
        services.AddSingleton(Mock.Of<IBus>());
        return services.BuildServiceProvider();
    }

    private sealed class SystemClock : IDateTimeOffsetAccessor
    {
        public DateTimeOffset Now => DateTimeOffset.Now;
    }
}
