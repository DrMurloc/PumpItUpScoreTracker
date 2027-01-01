using System.Globalization;
using System.IO.Compression;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class StepChartReleaseTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const int MoreThanOneWriteHolds = 230;
    private const int AmongTheLastWritten = 99;

    private static readonly DateTimeOffset NewYear = new(2027, 1, 1, 0, 5, 9, TimeSpan.Zero);

    private readonly List<StepChartRelease> _published = [];
    private readonly Dictionary<StepChartRelease, byte[]> _files = [];
    private readonly Guid[] _charts = new Guid[MoreThanOneWriteHolds + 1];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await new TestDataSeeder(fixture.DbContextFactory).EnsureMixAsync(MixIds.Phoenix2);
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        for (var at = 0; at < _charts.Length; at++)
        {
            var (song, chart) = (Guid.NewGuid(), _charts[at] = Guid.NewGuid());
            database.Song.Add(new SongEntity { Id = song, Name = $"Song {at}", Artist = "Example", ImagePath = "https://example.invalid/song.png", Type = "Arcade" });
            database.Chart.Add(new ChartEntity { Id = chart, SongId = song, OriginalMixId = MixIds.Phoenix2, Level = 7, Type = "Single" });
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart, MixId = MixIds.Phoenix2, Level = 7 });
        }

        await database.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string KeyOf(int chart) => $"Song_{chart}_-_Example_S7_ARCADE";

    private static byte[] Zip(string number, int charts)
    {
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            Write("version.txt", number);
            Write("page-content/stepchart-skills.json", "[{}, {}]");
            Write("page-content/chart-table.json", $"[{string.Join(",", Enumerable.Range(0, charts).Select(chart => $$"""{"name":"{{KeyOf(chart)}}","sord":"singles","level":7,"NPS":4.4}"""))}]");
            for (var chart = 0; chart < charts; chart++) Write($"{KeyOf(chart)}.json", """[[[0, 0.5, "l"], [4, 1.0, "r"]], [], {"chart_skill_summary": ["drill"], "nps_summary": 4.4, "STEPSTYPE": "pump-single", "METER": "7"}]""");

            void Write(string name, string content)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name, CompressionLevel.Fastest).Open());
                writer.Write(content);
            }
        }

        return memory.ToArray();
    }

    private StepChartRelease Publish(string number, DateTimeOffset at, int charts = MoreThanOneWriteHolds)
    {
        var zip = Zip(number, charts);
        var release = new StepChartRelease(int.Parse(number, CultureInfo.InvariantCulture), at, new Uri($"https://github.com/example/{number}.zip"), zip.Length);
        _published.Insert(0, release);
        _files[release] = zip;
        return release;
    }

    private TheSite Prepared(TheSite site)
    {
        site.Now = NewYear.AddDays(1);
        var gitHub = Mock.Get(site.Get<IGitHubClient>());
        gitHub.Setup(g => g.GetReleases(It.IsAny<CancellationToken>())).ReturnsAsync(() => _published.ToArray());
        gitHub.Setup(g => g.Download(It.IsAny<StepChartRelease>(), It.IsAny<CancellationToken>())).ReturnsAsync((StepChartRelease release, CancellationToken _) => new MemoryStream(_files[release]));
        return site;
    }

    private static async Task TheJobRuns(TheSite site)
    {
        var loads = new List<LoadStepChartReleaseCommand>();
        var look = ContextOf(new FindStepChartReleaseCommand());
        look.Setup(c => c.Publish(It.IsAny<LoadStepChartReleaseCommand>(), It.IsAny<CancellationToken>())).Callback((LoadStepChartReleaseCommand load, CancellationToken _) => loads.Add(load)).Returns(Task.CompletedTask);
        await site.Get<StepChartSaga>().Consume(look.Object);
        foreach (var load in loads) await site.Get<PiuCenterCrawlSaga>().Consume(ContextOf(load).Object);
    }

    private static Mock<ConsumeContext<T>> ContextOf<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        return context;
    }

    private static async Task<int?> NumberOn(TheSite site, Guid chart) => (await site.Send(new GetChartSkillProfilesQuery([chart]))).SingleOrDefault()?.DataVersion;

    private async Task<string[]> Kept()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<ChartStepChartEntity>().GroupBy(row => row.Vintage).OrderBy(vintage => vintage.Key).Select(vintage => $"{vintage.Key}: {vintage.Count()}").ToArrayAsync();
    }

    private async Task<StepChartReleaseEntity[]> Met()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<StepChartReleaseEntity>().OrderBy(row => row.PublishedAt).ToArrayAsync();
    }

    private async Task Run(string sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlRawAsync(sql);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task TheJobsMessageLeadsToTheReleaseOnTheBus()
    {
        Publish("122526", NewYear);
        await using var site = Prepared(await TheSite.WithItsBus(fixture));

        await site.Get<IBus>().Publish(new FindStepChartReleaseCommand());
        for (var i = 0; i < 600 && (await Met()).SingleOrDefault()?.LoadedAt == null; i++) await Task.Delay(100);

        Assert.Equal((122526, NewYear, site.Now), ((await Met()).Single().Number, (await Met()).Single().PublishedAt, (await Met()).Single().LoadedAt));
        Assert.Equal(["122526: 230"], await Kept());
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    [Trait("Verifies", "PIUC-010")]
    public async Task ReleasesOfAnyNumberAreLoadedOnceEachInTheOrderOfTheirDays()
    {
        var untouched = _charts[^1];
        await using var site = Prepared(new TheSite(fixture));
        await site.Get<IChartSkillMetricRepository>().ReplaceChartMetrics(untouched, PiuCenterMetrics.Source, [new ChartSkillMetric(untouched, PiuCenterMetrics.DataVersion, 50726, null)]);
        Publish("122526", NewYear);

        await TheJobRuns(site);
        Assert.Equal((122526, 50726), (await NumberOn(site, _charts[0]), await NumberOn(site, untouched)));
        var after = await EveryTable.Of(fixture);
        await TheJobRuns(site);
        Assert.Equal(after, await EveryTable.Of(fixture));

        Publish("010927", NewYear.AddDays(8));
        await TheJobRuns(site);
        await TheJobRuns(site);

        Assert.Equal((10927, 50726), (await NumberOn(site, _charts[0]), await NumberOn(site, untouched)));
        Assert.Equal(["10927: 230"], await Kept());
        Assert.Equal([122526, 10927], (await Met()).Select(row => row.Number));
        Mock.Get(site.Get<IGitHubClient>()).Verify(g => g.Download(It.IsAny<StepChartRelease>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    [Trait("Verifies", "PIUC-004")]
    public async Task AnUploadByHandCountsAndACrawlOfTheSameReleaseFetchesNothing()
    {
        Publish("122526", NewYear);
        await using var site = Prepared(new TheSite(fixture));

        await site.Get<PiuCenterCrawlSaga>().Consume(ContextOf(new ImportPiuCenterSnapshotCommand(_files[_published[0]])).Object);
        await TheJobRuns(site);

        Assert.Equal((122526, site.Now, site.Now), ((await Met()).Single().Number, (await Met()).Single().PublishedAt, (await Met()).Single().LoadedAt));
        Assert.Equal(122526, await NumberOn(site, _charts[0]));

        var piuCenter = Mock.Get(site.Get<IPiuCenterClient>());
        piuCenter.Setup(p => p.GetDataVersion(It.IsAny<CancellationToken>())).ReturnsAsync("122526");
        piuCenter.Setup(p => p.GetChartTable(It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Range(0, MoreThanOneWriteHolds).Select(chart => new PiuCenterChartListing(KeyOf(chart), ChartType.Single, 7, "", "ARCADE", [], 4.4m, "", 0, 0)).ToArray());
        await site.Get<PiuCenterCrawlSaga>().Consume(ContextOf(new CrawlPiuCenterCommand()).Object);

        piuCenter.Verify(p => p.GetChartPage(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(122526, await NumberOn(site, _charts[0]));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task ALoadThatBreaksOffInTheMiddleIsPutRightByTheNextRunAlsoAfterARestart()
    {
        Publish("122526", NewYear);
        await using (var site = Prepared(new TheSite(fixture))) await TheJobRuns(site);
        Publish("010927", NewYear.AddDays(8));
        await Run($"ALTER TABLE scores.ChartStepChart WITH NOCHECK ADD CONSTRAINT BreaksOff CHECK (Vintage <> '10927' OR ChartId <> '{_charts[AmongTheLastWritten]}')");
        await using (var site = Prepared(new TheSite(fixture))) await Assert.ThrowsAnyAsync<DbUpdateException>(() => TheJobRuns(site));
        Assert.Equal(["10927: 200", "122526: 30"], await Kept());
        Assert.Equal((null, null), ((await Met())[1].LoadedAt, (await Met())[1].WhyNot));
        await Run("ALTER TABLE scores.ChartStepChart DROP CONSTRAINT BreaksOff");

        await using (var site = Prepared(new TheSite(fixture))) await TheJobRuns(site);

        Assert.Equal(["10927: 230"], await Kept());
        Assert.NotNull((await Met())[1].LoadedAt);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AReleaseThatLostChartsChangesNothingAndIsLeftAloneAfterARestart()
    {
        await using (var site = Prepared(new TheSite(fixture)))
        {
            await site.Get<PiuCenterCrawlSaga>().Consume(ContextOf(new ImportPiuCenterSnapshotCommand(Zip("090126", MoreThanOneWriteHolds))).Object);
            await Run("DELETE scores.StepChartRelease");
            var before = await EveryTable.Of(fixture, "[scores].[StepChartRelease]");
            Publish("122526", NewYear, MoreThanOneWriteHolds - 20);

            var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => TheJobRuns(site));

            Assert.StartsWith("Release 122526 wasn’t loaded. 20 charts of the release before are missing. Nothing changed, and it isn’t tried again.\nSong_2", refused.Message);
            Assert.Equal(before, await EveryTable.Of(fixture, "[scores].[StepChartRelease]"));
        }

        await using var restarted = Prepared(new TheSite(fixture));
        await TheJobRuns(restarted);

        Assert.StartsWith("20 charts of the release before are missing. Song_2", (await Met()).Single().WhyNot);
        Mock.Get(restarted.Get<IGitHubClient>()).Verify(g => g.Download(It.IsAny<StepChartRelease>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task OfTwoCopiesOfTheSiteOneLoads()
    {
        await using var site = new TheSite(fixture);
        var releases = site.Get<IStepChartReleaseRepository>();

        var began = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => releases.TryBegin(NewYear, 122526, NewYear, CancellationToken.None)));
        Assert.Single(began, each => each);
        Assert.False(await releases.TryBegin(NewYear, 122526, NewYear.AddMinutes(9), CancellationToken.None));
        Assert.True(await releases.TryBegin(NewYear, 122526, NewYear.AddMinutes(11), CancellationToken.None));

        await releases.LetGo(NewYear, CancellationToken.None);
        Assert.True(await releases.TryBegin(NewYear, 122526, NewYear.AddMinutes(12), CancellationToken.None));

        await releases.Refuse(NewYear, new string('x', 3000), CancellationToken.None);
        Assert.False(await releases.TryBegin(NewYear, 122526, NewYear.AddDays(9), CancellationToken.None));
        Assert.Equal(1000, (await releases.GetAll(CancellationToken.None)).Single().WhyNot!.Length);
    }

    [Fact]
    [Trait("Verifies", "PIUC-010")]
    public async Task OnlyTheNumberOfAReleaseMayBeLongerThanItsColumn()
    {
        await using var site = new TheSite(fixture);
        var metrics = site.Get<IChartSkillMetricRepository>();
        var (one, two) = (_charts[0], _charts[1]);

        await metrics.ReplaceChartMetrics(one, PiuCenterMetrics.Source, [new ChartSkillMetric(one, PiuCenterMetrics.DataVersion, 122526, null), new ChartSkillMetric(one, PiuCenterMetrics.Nps, -4.5m, null)]);
        await metrics.ReplaceChartMetrics(two, PiuCenterMetrics.Source, [new ChartSkillMetric(two, PiuCenterMetrics.DataVersion, 99999, null)]);

        Assert.Equal([122526, -4.5m, 99999], (await metrics.GetMetrics([one, two], PiuCenterMetrics.Source)).OrderBy(metric => metric.ChartId == two).ThenBy(metric => metric.MetricName).Select(metric => metric.Value));
        await Assert.ThrowsAnyAsync<Exception>(() => metrics.ReplaceChartMetrics(one, PiuCenterMetrics.Source, [new ChartSkillMetric(one, PiuCenterMetrics.Nps, 122526, null)]));
    }
}
