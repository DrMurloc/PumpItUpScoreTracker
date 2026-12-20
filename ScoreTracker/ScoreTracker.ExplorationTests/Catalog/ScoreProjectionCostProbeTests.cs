using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.Catalog;

[ExcludeFromCodeCoverage]
public sealed class ScoreProjectionCostProbeTests
{
    private const double TierListWindow = 0.5;

    private static readonly int[] AnchorLevels = { 17, 19, 21, 23 };

    private static readonly int[] FolderOffsets = { 0, 2 };

    private const int PlayersPerLevel = 3;

    private readonly ITestOutputHelper _output;

    public ScoreProjectionCostProbeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [CatalogProbeFact]
    public async Task A_folder_scoped_projection_is_cheap_enough_to_compute_on_demand()
    {
        await using var services = BuildPorts();
        var projector = services.GetRequiredService<IScoreProjector>();
        var charts = services.GetRequiredService<IChartRepository>();
        var stats = services.GetRequiredService<IPlayerStatsReader>();

        var runs = new List<Run>();
        foreach (var chartType in new[] { ChartType.Single, ChartType.Double })
        foreach (var anchor in AnchorLevels)
        {
            var players = (await stats.GetPlayersByCompetitiveRange(MixEnum.Phoenix, chartType, anchor, 0.25,
                CancellationToken.None)).Take(PlayersPerLevel).ToArray();
            if (players.Length == 0)
            {
                _output.WriteLine($"{chartType} {anchor}: no players at this level, skipped.");
                continue;
            }

            foreach (var offset in FolderOffsets)
            {
                var level = anchor + offset;
                if (level > DifficultyLevel.Max) continue;
                var folder = (await charts.GetCharts(MixEnum.Phoenix, DifficultyLevel.From(level), chartType,
                    cancellationToken: CancellationToken.None)).ToArray();
                if (folder.Length == 0) continue;

                var targets = folder.Select(c => new ProjectionTarget(c.Id, (int)c.Level)).ToArray();
                foreach (var player in players)
                    runs.Add(await Measure(projector, chartType, player, anchor, level, targets, TierListWindow));
            }
        }

        Assert.True(runs.Count > 0,
            "No (player, folder) pair could be sampled — the configured database is not populated " +
            "enough for this probe to mean anything. Point CatalogProbe:ConnectionString at a " +
            "prod-synced database.");

        Report("folder-scoped, ±" + TierListWindow, runs);

        var atOne = new List<Run>();
        foreach (var run in runs.Where(r => r.Offset == 0))
        {
            var folder = (await charts.GetCharts(MixEnum.Phoenix, DifficultyLevel.From(run.Level), run.ChartType,
                cancellationToken: CancellationToken.None)).ToArray();
            atOne.Add(await Measure(projector, run.ChartType, run.UserId, run.Anchor, run.Level,
                folder.Select(c => new ProjectionTarget(c.Id, (int)c.Level)).ToArray(),
                PeerEstimator.CompetitiveWindow));
        }

        if (atOne.Count > 0) Report("same folders, ±" + PeerEstimator.CompetitiveWindow, atOne);

        var ownFolder = runs.Where(r => r.Offset == 0).ToArray();
        Assert.True(ownFolder.Any(r => r.Projected >= 3),
            "No player got a projection covering three or more charts in their own folder, so the " +
            "Score lens would be silent for everyone. Either the cohort read is broken or ±" +
            TierListWindow + " is too narrow for this population.");
    }

    private static async Task<Run> Measure(IScoreProjector projector, ChartType chartType, Guid userId,
        int anchor, int level, IReadOnlyCollection<ProjectionTarget> targets, double window)
    {
        var clock = Stopwatch.StartNew();
        var projected = await projector.Project(
            new ScoreProjectionRequest(MixEnum.Phoenix, chartType, userId, targets, window),
            CancellationToken.None);
        clock.Stop();
        return new Run(userId, chartType, anchor, level, level - anchor, targets.Count,
            projected.Scores.Count, projected.PeerCount, projected.MeanFreshness,
            clock.ElapsedMilliseconds);
    }

    private void Report(string label, IReadOnlyList<Run> runs)
    {
        _output.WriteLine("");
        _output.WriteLine($"── {label} — {runs.Count} runs ──");
        _output.WriteLine("type   anchor  folder  charts  projected  coverage    peers  fresh    ms");
        foreach (var r in runs.OrderBy(r => r.ChartType).ThenBy(r => r.Anchor).ThenBy(r => r.Level))
            _output.WriteLine(
                $"{r.ChartType,-7}{r.Anchor,-8}{r.Level,-8}{r.Charts,-8}{r.Projected,-11}" +
                $"{r.Projected / (double)Math.Max(1, r.Charts),-12:P0}{r.Peers,-7}" +
                $"{r.MeanFreshness,-9:P0}{r.Milliseconds,6}");

        var times = runs.Select(r => r.Milliseconds).OrderBy(m => m).ToArray();
        _output.WriteLine(
            $"median {times[times.Length / 2]}ms · p95 {times[(int)(times.Length * 0.95) % times.Length]}ms · " +
            $"max {times[^1]}ms · mean coverage " +
            $"{runs.Average(r => r.Projected / (double)Math.Max(1, r.Charts)):P0}");

        foreach (var group in runs.GroupBy(r => r.Offset).OrderBy(g => g.Key))
            _output.WriteLine(
                $"  folder {(group.Key >= 0 ? "+" : "")}{group.Key}: mean coverage " +
                $"{group.Average(r => r.Projected / (double)Math.Max(1, r.Charts)):P0} · " +
                $"{group.Count(r => r.Projected < 3)}/{group.Count()} runs under the 3-chart floor");
    }

    private sealed record Run(Guid UserId, ChartType ChartType, int Anchor, int Level, int Offset,
        int Charts, int Projected, int Peers, double MeanFreshness, long Milliseconds);

    private static ServiceProvider BuildPorts()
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
        services.AddTransient<IScoreProjector, ScoreProjector>();
        return services.BuildServiceProvider();
    }
}
