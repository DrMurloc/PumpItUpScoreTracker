using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class StoredScoreReaderTests : IAsyncLifetime
{
    private const string Tool = "api:capture-tool";

    private static readonly DateTimeOffset ImportStarted = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Played = ImportStarted.AddHours(-3);
    private static readonly DateTimeOffset AsItWasSaved = ImportStarted.AddSeconds(40);
    private static readonly JudgementCounts Judged = new(900, 40, 5, 2, 3);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public StoredScoreReaderTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFChartRepository Charts() => new(new MemoryCache(new MemoryCacheOptions()), _fixture.DbContextFactory);

    private EFStoredScoreReader Reader() => new(_fixture.DbContextFactory, Charts());

    private EFPhoenixRecordsRepository Records() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()), Charts(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));

    private async Task<Guid> OpenSession(Guid userId, string source, DateTimeOffset startedAt)
    {
        var id = Guid.NewGuid();
        await new EFScoreSessionRepository(_fixture.DbContextFactory).Open(id, userId, MixEnum.Phoenix, source, null,
            null, startedAt);
        return id;
    }

    private Task KeepRecord(ScoreJournalEntry entry) =>
        new EFScoreJournalRepository(_fixture.DbContextFactory).Append(entry, CancellationToken.None);

    private Task KeepPlays(params ScoreJournalEntry[] entries) =>
        new EFScoreJournalRepository(_fixture.DbContextFactory).AppendObservations(entries, CancellationToken.None);

    private static ScoreJournalEntry Pass(Guid userId, Guid chartId, DateTimeOffset at, string source,
        Guid? sessionId, JudgementCounts? judgements = null, MixEnum mix = MixEnum.Phoenix)
    {
        return new ScoreJournalEntry(at, source, userId, chartId, 950_000, PhoenixPlate.FairGame, false, mix,
            sessionId, judgements);
    }

    private static ScoreJournalEntry StageBreak(Guid userId, Guid chartId, DateTimeOffset at, Guid? sessionId)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.OfficialImportSource, userId, chartId, null, null, true,
            MixEnum.Phoenix, sessionId, IsStageBroken: true);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public async Task AnImportsRowsAreToldApartByWhenItStarted()
    {
        var userId = await _seed.SeedUserAsync();
        var undatedCard = await _seed.SeedPhoenixChartAsync(18);
        var datedCard = await _seed.SeedPhoenixChartAsync(19);
        var recentPlay = await _seed.SeedPhoenixChartAsync(20);
        var stageBreak = await _seed.SeedPhoenixChartAsync(21);
        var session = await OpenSession(userId, ScoreJournalEntry.OfficialImportSource, ImportStarted);
        const string import = ScoreJournalEntry.OfficialImportSource;
        await KeepPlays(Pass(userId, recentPlay, Played, import, session, Judged),
            StageBreak(userId, stageBreak, Played.AddMinutes(4), session));
        await KeepRecord(Pass(userId, datedCard, Played.AddMinutes(8), import, session));
        await KeepRecord(Pass(userId, undatedCard, AsItWasSaved, import, session));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { recentPlay, stageBreak, datedCard }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(Judged, stored.Plays[0].Judgements);
        Assert.True(stored.Plays[1].IsStageBroken);
        Assert.Equal(undatedCard, Assert.Single(stored.ChartsPassedOutsidePlays));
        Assert.Empty(stored.EarlierJudgedPlays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public async Task ASongListAToolReadStandsBesideItsRealPlaysAndIsNone()
    {
        var userId = await _seed.SeedUserAsync();
        var played = await _seed.SeedPhoenixChartAsync(20);
        var listed = await _seed.SeedPhoenixChartAsync(21);
        var sitting = await OpenSession(userId, Tool, Played.AddMinutes(1));
        await KeepPlays(Pass(userId, played, Played, Tool, sitting, Judged),
            Pass(userId, played, Played.AddMinutes(4), Tool, sitting));
        await KeepPlays(Pass(userId, listed, Played, "api:watcher-songlist", sitting));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { played, played }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(listed, Assert.Single(stored.ChartsPassedOutsidePlays));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    [Trait("Verifies", "GHOST-002")]
    public async Task OnlyThePlayersOwnPlaysOnTheMixsOrdinaryChartsAreRead()
    {
        var userId = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var ghost = await _seed.SeedGhostChartAsync(20);
        await _seed.AddToMixAsync(chartId, TestDataSeeder.Phoenix2MixId, 20);
        await KeepPlays(Pass(userId, chartId, Played, Tool, null, Judged),
            Pass(userId, ghost, Played.AddMinutes(4), Tool, null, Judged),
            Pass(userId, chartId, Played.AddMinutes(8), Tool, null, Judged, MixEnum.Phoenix2));
        await KeepPlays(Pass(somebodyElse, chartId, Played.AddMinutes(12), Tool, null, Judged));
        foreach (var held in new[] { chartId, ghost })
            await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
                new RecordedPhoenixScore(held, 950_000, PhoenixPlate.FairGame, false, Played));
        await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(chartId, 1_000_000, PhoenixPlate.PerfectGame, false, Played),
            SeasonId.From(2026, 4));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(Played, Assert.Single(stored.Plays).OccurredAt);
        var record = Assert.Single(stored.Records);
        Assert.Equal((chartId, (PhoenixScore?)950_000, (PhoenixPlate?)PhoenixPlate.FairGame, false),
            (record.ChartId, record.Score, record.Plate, record.IsBroken));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public async Task APassFromBeforeJudgmentsWereKeptIsRememberedForTheChartsPlayedSince()
    {
        var userId = await _seed.SeedUserAsync();
        var passedLongAgo = await _seed.SeedPhoenixChartAsync(21);
        var brokenLongAgo = await _seed.SeedPhoenixChartAsync(22);
        var longAgo = new DateTimeOffset(2025, 3, 1, 12, 0, 0, TimeSpan.Zero);
        await KeepRecord(Pass(userId, passedLongAgo, longAgo, ScoreJournalEntry.BackfillSource, null));
        await KeepRecord(Pass(userId, brokenLongAgo, longAgo, ScoreJournalEntry.BackfillSource, null) with
        {
            IsBroken = true
        });
        await KeepPlays(Pass(userId, passedLongAgo, Played, Tool, null, Judged),
            Pass(userId, brokenLongAgo, Played.AddMinutes(4), Tool, null, Judged));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { passedLongAgo, brokenLongAgo }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(passedLongAgo, Assert.Single(stored.ChartsPassedOutsidePlays));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task ThePlayersOfAMixAreThoseWithARecordOrAPlayThere()
    {
        var recorded = await _seed.SeedUserAsync();
        var played = await _seed.SeedUserAsync();
        var both = await _seed.SeedUserAsync();
        var elsewhere = await _seed.SeedUserAsync();
        await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chartId, TestDataSeeder.Phoenix2MixId, 20);
        foreach (var userId in new[] { recorded, both })
            await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
                new RecordedPhoenixScore(chartId, 950_000, PhoenixPlate.FairGame, false, Played));
        foreach (var userId in new[] { played, both })
            await KeepPlays(StageBreak(userId, chartId, Played, null));
        await KeepPlays(Pass(elsewhere, chartId, Played, Tool, null, Judged, MixEnum.Phoenix2));

        var players = await Reader().GetPlayers(MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(new[] { recorded, played, both }.Order(), players.Order());
    }
}
