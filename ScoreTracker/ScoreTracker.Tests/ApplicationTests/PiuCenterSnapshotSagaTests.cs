using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PiuCenterSnapshotSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IExternalChartAliasRepository> _aliases = new();
    private readonly Mock<IChartFolderBaselineRepository> _baselines = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();

    public PiuCenterSnapshotSagaTests()
    {
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of());
    }

    private readonly Mock<IChartStepChartRepository> _stepCharts = new();
    private readonly Mock<IStepFileStore> _stepStore = new();

    private PiuCenterSnapshotSaga BuildSaga()
    {
        var (clock, releases) = (FakeDateTime.At(Now).Object, new StepReleasesInMemory());
        var ingest = new StepChartIngest(_stepCharts.Object, _stepStore.Object, clock, NullLogger<StepChartIngest>.Instance);
        return new PiuCenterSnapshotSaga(_aliases.Object, _metrics.Object, _charts.Object,
            clock, _baselines.Object, ingest, new StepChartDesk(), Mock.Of<IGitHubClient>(), releases, new StepChartReleases(releases, _stepCharts.Object, clock), Mock.Of<IMediator>(), NullLogger<PiuCenterSnapshotSaga>.Instance);
    }

    private Task Load(SnapshotBuilder snapshot)
    {
        var context = new Mock<ConsumeContext<ImportPiuCenterSnapshotCommand>>();
        context.SetupGet(c => c.Message).Returns(new ImportPiuCenterSnapshotCommand(snapshot.Build()));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return BuildSaga().Consume(context.Object);
    }

    private void Given(IEnumerable<Chart> charts, params ExternalChartAlias[] aliases)
    {
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.ToArray());
        _aliases.Setup(a => a.GetAliases(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(aliases);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-011")]
    [Trait("Verifies", "PIUC-015")]
    public async Task TheBaselineSweepDerivesHoldSharePerMixWithThePhoenixFallback()
    {
        var chartId = Guid.NewGuid();
        var chart = new ChartBuilder().WithId(chartId).WithType(ChartType.Double).WithLevel(20).Build();
        Given([chart]);
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [chartId] = new[]
                {
                    new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, 156m, null),
                    new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, 848m, null)
                }
            });
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of(
            chart with { Mix = MixEnum.Phoenix, NoteCount = 1000 },
            chart with { Mix = MixEnum.Phoenix2, NoteCount = null }));

        await Load(new SnapshotBuilder());

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
            _baselines.Verify(b => b.ReplaceBaselines(mix, It.Is<IReadOnlyList<ChartFolderBaseline>>(rows =>
                    rows.Any(r => r.Badge == PiuCenterMetrics.HoldShare && r.PresentCount == 1 &&
                                  r.DrenchedCutoff == 0.844m)),
                It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-006")]
    [Trait("Verifies", "PIUC-007")]
    public async Task NewTableKeysAutoMatchByNormalizedIdentityOrParkForAdminResolution()
    {
        var chart = new ChartBuilder().WithSongName("Allegro Più Mosso").WithArtist("DM Ashura").WithLevel(17)
            .Build();
        Given([chart]);

        await Load(new SnapshotBuilder().WithChart("Allegro_Piu_Mosso_-_DM_Ashura_S17_ARCADE", 17).WithChart("Some_Unknown_Song_-_Nobody_S15_ARCADE", 15));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
            list.Any(x => x.ExternalKey == "Allegro_Piu_Mosso_-_DM_Ashura_S17_ARCADE" && x.ChartId == chart.Id &&
                          x.Status == ExternalAliasStatus.Auto) &&
            list.Any(x => x.ExternalKey == "Some_Unknown_Song_-_Nobody_S15_ARCADE" && x.ChartId == null)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-007")]
    public async Task CaseTwinKeysAreNotTreatedAsNewAliases()
    {
        var chart = new ChartBuilder().Build();
        Given([chart], new ExternalChartAlias("Fallen_Angel_-_DM_Ashura_S19_ARCADE", chart.Id, ExternalAliasStatus.Manual, Now));

        await Load(new SnapshotBuilder().WithChart("Fallen_Angel_-_DM_Ashura_S19_ARCADE", 19).WithChart("Fallen_Angel_-_DM_Ashura_s19_ARCADE", 19));

        _aliases.Verify(a => a.SaveAliases(It.IsAny<string>(), It.IsAny<IEnumerable<ExternalChartAlias>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PIUC-007")]
    public async Task OfTwoSpellingsThatAreBothNewOnlyOneIsKept()
    {
        Given([new ChartBuilder().Build()]);

        await Load(new SnapshotBuilder().WithChart("Fallen_Angel_-_DM_Ashura_S19_ARCADE", 19).WithChart("Fallen_Angel_-_DM_Ashura_s19_ARCADE", 19));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list => list.Count() == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-008")]
    public async Task AParkedAliasIsRetriedAgainstTheCatalogWithEverySnapshot()
    {
        var chart = new ChartBuilder().WithSongName("Bad Apple!!").WithArtist("Masayoshi Minoshima")
            .WithLevel(17).Build();
        var key = "Bad_Apple!!_-_Masayoshi_Minoshima_S17_ARCADE";
        Given([chart], new ExternalChartAlias(key, null, ExternalAliasStatus.Auto, Now.AddMonths(-2)));

        await Load(new SnapshotBuilder().WithChart(key, 17));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
                list.Single().ExternalKey == key && list.Single().ChartId == chart.Id &&
                list.Single().LastCheckedAt == Now),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AManuallyParkedAliasIsLeftAlone()
    {
        var chart = new ChartBuilder().WithSongName("Bad Apple!!").WithArtist("Masayoshi Minoshima")
            .WithLevel(17).Build();
        var key = "Bad_Apple!!_-_Masayoshi_Minoshima_S17_ARCADE";
        Given([chart], new ExternalChartAlias(key, null, ExternalAliasStatus.Manual, Now.AddMonths(-2)));

        await Load(new SnapshotBuilder().WithChart(key, 17));

        _aliases.Verify(a => a.SaveAliases(It.IsAny<string>(), It.IsAny<IEnumerable<ExternalChartAlias>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PIUC-006")]
    [Trait("Verifies", "PIUC-007")]
    public async Task ARejectedKeyNeitherBindsNorBlocksTheChartItNamed()
    {
        var chart = new ChartBuilder().WithSongName("Gargoyle - FULL SONG -").WithArtist("Sanxion7")
            .WithSongType(SongType.FullSong).WithLevel(21).Build();
        const string rejected = "Gargoyle_-_FULL_SONG_-_v2_-_Sanxion7_S21_FULLSONG";
        const string survivor = "Gargoyle_-_FULL_SONG_-_v1_-_Sanxion7_S21_INFOBAR_TITLE_FULLSONG";
        Given([chart], new ExternalChartAlias(rejected, chart.Id, ExternalAliasStatus.Auto, Now.AddMonths(-2)));

        await Load(new SnapshotBuilder().WithChart(rejected, 21).WithChart(survivor, 21));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
                list.Single().ExternalKey == survivor && list.Single().ChartId == chart.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-007")]
    public async Task AnArtistsLocalizedParentheticalDoesNotBlockTheMatch()
    {
        var chart = new ChartBuilder().WithSongName("BANG BANG").WithArtist("IVE (아이브)").WithLevel(15).Build();
        var key = "BANG_BANG_-_IVE_S15_ARCADE";
        Given([chart]);

        await Load(new SnapshotBuilder().WithChart(key, 15));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
            list.Single().ExternalKey == key && list.Single().ChartId == chart.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-007")]
    public async Task AnExactArtistBeatsTheStrippedFallback()
    {
        var exact = new ChartBuilder().WithSongName("Cover Me").WithArtist("AKB48").WithLevel(15).Build();
        var qualified = new ChartBuilder().WithSongName("Cover Me").WithArtist("AKB48 (Cover)").WithLevel(15)
            .Build();
        var key = "Cover_Me_-_AKB48_S15_ARCADE";
        Given([qualified, exact]);

        await Load(new SnapshotBuilder().WithChart(key, 15));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
            list.Single().ExternalKey == key && list.Single().ChartId == exact.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotFoundCandidateFlipsToAutoWhenItsKeyAppearsUpstream()
    {
        var chart = new ChartBuilder().Build();
        var key = "Pandora_-_KARA_S15_ARCADE";
        Given([chart], new ExternalChartAlias(key, chart.Id, ExternalAliasStatus.NotFound, Now.AddMonths(-2)));

        await Load(new SnapshotBuilder().WithChart(key, 15));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
                list.Single().ExternalKey == key && list.Single().Status == ExternalAliasStatus.Auto &&
                list.Single().ChartId == chart.Id && list.Single().LastCheckedAt == Now),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PIUC-001")]
    [Trait("Verifies", "PIUC-010")]
    public async Task ABoundChartBanksWhatItsPageSays()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var key = "Repentance_-_Abel_D20_ARCADE";
        IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>> banked = null!;
        Given([chart], new ExternalChartAlias(key, chart.Id, ExternalAliasStatus.Auto, Now));
        _metrics.Setup(m => m.ReplaceChartMetrics(PiuCenterMetrics.Source, It.IsAny<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>>(), It.IsAny<CancellationToken>()))
            .Callback((string _, IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>> byChart, CancellationToken _) => banked = byChart).Returns(Task.CompletedTask);

        await Load(new SnapshotBuilder("050726").WithChart(key, 20, """
            [[[0, 0.5, "l"], [4, 0.5, "r"], [1, 1.0, "r"], [2, 1.5, "l"]], [[3, 2.0, 3.0, "l"]],
             {"chart_skill_summary": ["bracket_drill", "run"], "nps_summary": 12.0, "Hold ticks": [[2.0, 3.0, 12]], "Segments": [[0.5, 1.0], [1.0, 3.0]],
              "Segment metadata": [{"level": 19.0, "Skill badges": ["twist_90", "run"], "rare skills": ["bracket drill-5"]}, {"level": 20.0, "Skill badges": ["run"], "rare skills": []}]}]
            """, "doubles"));

        var rows = banked[chart.Id].ToDictionary(row => row.MetricName, row => row.Value);
        Assert.Equal((50726m, 12m), (rows[PiuCenterMetrics.DataVersion], rows[PiuCenterMetrics.Nps]));
        Assert.Equal((1m, 2m), (rows["top3:bracket_drill"], rows["top3:run"]));
        Assert.Equal((0.5m, 1m), (rows["badge_fraction:twist_90"], rows["badge_fraction:run"]));
        Assert.Equal((1m, 1m), (rows["last_segment_badge:run"], rows["rare:bracket drill-5"]));
        Assert.Equal((3m, 1m, 12m), (rows[PiuCenterMetrics.TapRows], rows[PiuCenterMetrics.HoldRows], rows[PiuCenterMetrics.HoldTicks]));
    }

    [Fact]
    [Trait("Verifies", "PIUC-001")]
    [Trait("Verifies", "PIUC-014")]
    public async Task ASnapshotBindsItsKeysAndBanksEveryChartInOneWrite()
    {
        var slam = new ChartBuilder().WithSongName("Slam").WithArtist("Novasonic").WithLevel(7).Build();
        var repentance = new ChartBuilder().WithSongName("Repentance").WithArtist("Abel").WithLevel(20).Build();
        Given([slam, repentance]);

        await Load(new SnapshotBuilder().WithChart("Slam_-_Novasonic_S7_ARCADE").WithChart("Repentance_-_Abel_S20_ARCADE", 20));

        _aliases.Verify(a => a.SaveAliases(PiuCenterMetrics.Source, It.Is<IEnumerable<ExternalChartAlias>>(list =>
            list.Select(alias => alias.ChartId).ToHashSet().SetEquals(new Guid?[] { slam.Id, repentance.Id })), It.IsAny<CancellationToken>()), Times.Once);
        _metrics.Verify(m => m.ReplaceChartMetrics(PiuCenterMetrics.Source,
            It.Is<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>>(byChart => byChart.Keys.ToHashSet().SetEquals(new[] { slam.Id, repentance.Id })), It.IsAny<CancellationToken>()), Times.Once);
        _metrics.Verify(m => m.ReplaceChartMetrics(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
