using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PhoenixRecordsRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset RecordedAt = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public PhoenixRecordsRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task HasALetterAsync(Guid player, Guid chart, MixEnum mix, bool isBroken, int? score)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.Add(new BestAttemptEntity
        {
            Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = MixIds.For(mix), LetterGrade = nameof(XXLetterGrade.A), IsBroken = isBroken, Score = score, RecordedDate = RecordedAt
        });
        await database.SaveChangesAsync();
    }

    private EFPhoenixRecordsRepository BuildRepository() =>
        new(_fixture.DbContextFactory,
            new MemoryCache(new MemoryCacheOptions()),
            Mock.Of<IChartRepository>(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())),
            Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(),
            new PeerScoreStore(_fixture.DbContextFactory));

    [Fact]
    public async Task GetPlayerScoresInLevelRangeReadsTheBandAndNothingOutsideIt()
    {
        var userId = await _seed.SeedUserAsync();
        var stranger = await _seed.SeedUserAsync();
        var below = await _seed.SeedPhoenixChartAsync(18);
        var low = await _seed.SeedPhoenixChartAsync(19);
        var high = await _seed.SeedPhoenixChartAsync(21);
        var above = await _seed.SeedPhoenixChartAsync(22);
        var doubles = await _seed.SeedPhoenixChartAsync(20, "Double");

        var writer = BuildRepository();
        foreach (var chartId in new[] { below, low, high, above, doubles })
            await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
                PhoenixScore.From(950000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, stranger, new RecordedPhoenixScore(low,
            PhoenixScore.From(910000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));

        var read = (await BuildRepository().GetPlayerScoresInLevelRange(MixEnum.Phoenix, new[] { userId },
            ChartType.Single, 19, 21)).ToArray();

        Assert.Equal(new[] { low, high }.OrderBy(g => g), read.Select(r => r.ChartId).OrderBy(g => g));
        Assert.All(read, r => Assert.Equal(userId, r.UserId));
    }

    [Fact]
    public async Task GetPlayerScoresInLevelRangeLeavesOutBrokenRuns()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);

        await BuildRepository().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(880000), PhoenixPlate.SuperbGame, IsBroken: true, RecordedAt));

        var read = await BuildRepository().GetPlayerScoresInLevelRange(MixEnum.Phoenix, new[] { userId },
            ChartType.Single, 19, 21);

        Assert.Empty(read);
    }

    [Fact]
    [Trait("Verifies", "MERGE-007")]
    public async Task TheOldestAndNewestRecordAreOfEveryMixAndOfOneAccount()
    {
        var (userId, stranger, empty) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var (first, second) = (await _seed.SeedPhoenixChartAsync(20), await _seed.SeedPhoenixChartAsync(21));
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            PhoenixRecordEntity Record(Guid player, Guid chart, int daysLater, short season = 0) => new()
                { Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = MixIds.Phoenix, SeasonId = season, RecordedDate = RecordedAt.AddDays(daysLater), Score = 950_000 };
            database.AddRange(Record(userId, first, 0), Record(userId, second, 40), Record(userId, second, 90, 1), Record(stranger, first, -400), Record(stranger, second, 400));
            database.Add(new BestAttemptEntity { Id = Guid.NewGuid(), UserId = userId, ChartId = first, MixId = MixIds.XX, RecordedDate = RecordedAt.AddDays(-7), LetterGrade = "S" });
            await database.SaveChangesAsync();
        }

        Assert.Equal(new RecordDates(RecordedAt.AddDays(-7), RecordedAt.AddDays(40)), await BuildRepository().GetRecordDates(userId));
        Assert.Null(await BuildRepository().GetRecordDates(empty));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-002")]
    public async Task AChartsPublicScoresAreTheScoresOfEverybodyPublicAndAPrivatePlayerIsMarkedAndUnnamed()
    {
        var (first, second) = (await _seed.SeedUserAsync("FIRST"), await _seed.SeedUserAsync("SECOND"));
        var (hidden, unplayed) = (await _seed.SeedUserAsync("HIDDEN", false), await _seed.SeedUserAsync("UNPLAYED"));
        var (chart, other) = (await _seed.SeedPhoenixChartAsync(20), await _seed.SeedPhoenixChartAsync(21));
        await _seed.EnsureMixAsync(MixIds.Phoenix2);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            PhoenixRecordEntity Record(Guid player, Guid on, Guid mix, int? score, bool isBroken = false, short season = 0) => new()
                { Id = Guid.NewGuid(), UserId = player, ChartId = on, MixId = mix, SeasonId = season, RecordedDate = RecordedAt, Score = score, IsBroken = isBroken };
            database.AddRange(Record(first, chart, MixIds.Phoenix, 990_000), Record(second, chart, MixIds.Phoenix, 700_000, true), Record(hidden, chart, MixIds.Phoenix, 995_000),
                Record(unplayed, chart, MixIds.Phoenix, null), Record(unplayed, chart, MixIds.Phoenix2, 999_000), Record(unplayed, chart, MixIds.Phoenix, 999_000, season: 1),
                Record(unplayed, other, MixIds.Phoenix, 999_000));
            await database.SaveChangesAsync();
        }

        var everybody = (await BuildRepository().GetRecordedUserScores(MixEnum.Phoenix, chart)).ToArray();
        var ofPublicPlayers = await BuildRepository().GetPhoenixScores(MixEnum.Phoenix, new[] { first, second, unplayed }, chart);

        Assert.Equal(new[] { first, second }.Order(), ofPublicPlayers.Select(s => s.UserId).Order());
        Assert.Equal(ofPublicPlayers.OrderBy(s => s.UserId), everybody.Where(s => s.IsPublic).OrderBy(s => s.UserId));
        var unnamed = Assert.Single(everybody, s => !s.IsPublic);
        Assert.Equal((hidden, "Anonymous"), (unnamed.UserId, unnamed.UserName.ToString()));
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task APlayerIsActiveWithARecordOnTheMixSinceThenAndHasRecordsHoweverOldTheyAre()
    {
        var (active, idle) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var (elsewhere, onlyInASeason) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var (first, second) = (await _seed.SeedPhoenixChartAsync(20), await _seed.SeedPhoenixChartAsync(21));
        await _seed.EnsureMixAsync(MixIds.Phoenix2);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            PhoenixRecordEntity Record(Guid player, Guid chart, int daysLater, Guid mix, short season = 0) => new()
                { Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = mix, SeasonId = season, RecordedDate = RecordedAt.AddDays(daysLater), Score = 950_000 };
            database.AddRange(Record(active, first, 0, MixIds.Phoenix), Record(active, second, -300, MixIds.Phoenix), Record(idle, first, -1, MixIds.Phoenix),
                Record(idle, second, -300, MixIds.Phoenix), Record(elsewhere, first, 5, MixIds.Phoenix2), Record(onlyInASeason, first, 5, MixIds.Phoenix, 1));
            await database.SaveChangesAsync();
        }

        IScoreReader reader = BuildRepository();
        Assert.Equal(active, Assert.Single(await reader.GetActiveUserIds(MixEnum.Phoenix, RecordedAt)));
        Assert.Equal(new[] { active, idle }.Order(), (await reader.GetUsersWithRecords(MixEnum.Phoenix, SeasonId.AllTime)).Order());
    }

    [Fact]
    public async Task UpdateBestAttemptInsertsANewRecordReadableViaGetRecordedScore()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));

        var retrieved = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, userId, chartId);

        Assert.NotNull(retrieved);
        Assert.Equal(chartId, retrieved!.ChartId);
        Assert.Equal(950000, (int)retrieved.Score!.Value);
        Assert.Equal(PhoenixPlate.SuperbGame, retrieved.Plate);
        Assert.False(retrieved.IsBroken);
        Assert.Equal(RecordedAt, retrieved.RecordedDate);
    }

    [Fact]
    public async Task GetPlayerScoresExcludesBrokenRowsFromCohortReads()
    {
        var passer = await _seed.SeedUserAsync();
        var breaker = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(level: 20, type: "Double");
        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, passer, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, breaker, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(400000), null, true, RecordedAt));

        var byChartIds = (await BuildRepository().GetPlayerScores(MixEnum.Phoenix, new[] { passer, breaker },
            new[] { chartId })).ToArray();
        var byLevel = (await BuildRepository().GetPlayerScores(MixEnum.Phoenix, new[] { passer, breaker },
            ChartType.Double, DifficultyLevel.From(20))).ToArray();

        Assert.Equal(passer, Assert.Single(byChartIds).UserId);
        Assert.Equal(passer, Assert.Single(byLevel).userId);
    }

    [Fact]
    public async Task GetBrokenBestsReturnsOnlyTheBrokenRowsOfTheRequestedPlayersAndCharts()
    {
        var passer = await _seed.SeedUserAsync();
        var breaker = await _seed.SeedUserAsync();
        var stranger = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(level: 20, type: "Double");
        var otherChart = await _seed.SeedPhoenixChartAsync(level: 21, type: "Double");
        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, passer, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, breaker, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(400000), null, true, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, breaker, new RecordedPhoenixScore(otherChart,
            PhoenixScore.From(400000), null, true, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, stranger, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(400000), null, true, RecordedAt));

        var broken = (await BuildRepository().GetBrokenBests(MixEnum.Phoenix, new[] { passer, breaker },
            new[] { chartId })).ToArray();

        var row = Assert.Single(broken);
        Assert.Equal(breaker, row.UserId);
        Assert.Equal(chartId, row.ChartId);
    }

    [Fact]
    public async Task UpdateBestAttemptRoundTripsTheJudgementBreakdown()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();
        var judgements = new JudgementCounts(1100, 14, 1, 1, 14);

        await BuildRepository().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(978147), PhoenixPlate.FairGame, false, RecordedAt, Judgements: judgements));

        var retrieved = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, userId, chartId);
        Assert.NotNull(retrieved);
        Assert.Equal(judgements, retrieved!.Judgements);

        await BuildRepository().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(990000), PhoenixPlate.SuperbGame, false, RecordedAt));
        var cleared = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, userId, chartId);
        Assert.Null(cleared!.Judgements);
    }

    [Fact]
    public async Task UpdateBestAttemptOverwritesAnExistingRecordWithoutGuardingAgainstLowerScores()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(980000), PhoenixPlate.ExtremeGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var retrieved = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, userId, chartId);

        Assert.NotNull(retrieved);
        Assert.Equal(950000, (int)retrieved!.Score!.Value);
        Assert.Equal(PhoenixPlate.SuperbGame, retrieved.Plate);
    }

    [Fact]
    public async Task GetRecordedScoresReturnsOnlyTheRequestedUsersRecords()
    {
        var userA = await _seed.SeedUserAsync();
        var userB = await _seed.SeedUserAsync();
        var chartX = await _seed.SeedChartAsync();
        var chartY = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userA, new RecordedPhoenixScore(chartX,
            PhoenixScore.From(900000), PhoenixPlate.TalentedGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userA, new RecordedPhoenixScore(chartY,
            PhoenixScore.From(910000), PhoenixPlate.MarvelousGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userB, new RecordedPhoenixScore(chartX,
            PhoenixScore.From(920000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var reader = BuildRepository();
        var userAScores = (await reader.GetRecordedScores(MixEnum.Phoenix, userA)).ToList();
        var userBScores = (await reader.GetRecordedScores(MixEnum.Phoenix, userB)).ToList();

        Assert.Equal(2, userAScores.Count);
        Assert.Contains(userAScores, s => s.ChartId == chartX);
        Assert.Contains(userAScores, s => s.ChartId == chartY);
        Assert.Single(userBScores);
        Assert.Equal(chartX, userBScores[0].ChartId);
    }

    [Fact]
    public async Task GetRecordedScoreReturnsNullWhenNoRecordExists()
    {
        var retrieved = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, Guid.NewGuid(), Guid.NewGuid());

        Assert.Null(retrieved);
    }

    [Theory]
    [InlineData(PhoenixPlate.RoughGame)]
    [InlineData(PhoenixPlate.FairGame)]
    [InlineData(PhoenixPlate.TalentedGame)]
    [InlineData(PhoenixPlate.MarvelousGame)]
    [InlineData(PhoenixPlate.SuperbGame)]
    [InlineData(PhoenixPlate.ExtremeGame)]
    [InlineData(PhoenixPlate.UltimateGame)]
    [InlineData(PhoenixPlate.PerfectGame)]
    public async Task PlateRoundTripsThroughTheStringColumnForEveryEnumValue(PhoenixPlate plate)
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(900000), plate, false, RecordedAt));

        var retrieved = await BuildRepository().GetRecordedScore(MixEnum.Phoenix, userId, chartId);

        Assert.NotNull(retrieved);
        Assert.Equal(plate, retrieved!.Plate);
    }

    [Fact]
    public async Task ChartScoreAggregatesCountPgsWrittenThroughUpdateBestAttempt()
    {
        var pgUser = await _seed.SeedUserAsync();
        var passUser = await _seed.SeedUserAsync();
        var breakUser = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, pgUser, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(1000000), PhoenixPlate.PerfectGame, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, passUser, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, breakUser, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(900000), PhoenixPlate.RoughGame, IsBroken: true, RecordedAt));

        var aggregates = await BuildRepository().GetAllChartScoreAggregates(
            MixEnum.Phoenix, CancellationToken.None);

        var aggregate = Assert.Single(aggregates, a => a.ChartId == chartId);
        Assert.Equal(3, aggregate.Count);
        Assert.Equal(2, aggregate.PassCount);
        Assert.Equal(1, aggregate.PgCount);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-013")]
    public async Task TheChartsAskedForAreCountedAsAmongAllAndNoOthersWithThem()
    {
        var users = new[] { await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedUserAsync() };
        var many = await _seed.SeedChartAsync();
        var one = await _seed.SeedChartAsync();
        var notAsked = await _seed.SeedChartAsync();
        var unplayed = await _seed.SeedChartAsync();
        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, users[0], new RecordedPhoenixScore(many,
            PhoenixScore.From(1000000), PhoenixPlate.PerfectGame, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, users[1], new RecordedPhoenixScore(many,
            PhoenixScore.From(900000), PhoenixPlate.RoughGame, IsBroken: true, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, users[2], new RecordedPhoenixScore(many,
            null, null, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix2, users[2], new RecordedPhoenixScore(many,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));
        foreach (var chart in new[] { one, notAsked })
            await writer.UpdateBestAttempt(MixEnum.Phoenix, users[0], new RecordedPhoenixScore(chart,
                PhoenixScore.From(950000), PhoenixPlate.SuperbGame, IsBroken: false, RecordedAt));
        IScoreReader scores = BuildRepository();

        var asked = (await scores.GetChartScoreAggregates(MixEnum.Phoenix, new[] { many, one, unplayed })).ToArray();

        Assert.Equal(new[] { new ChartScoreAggregate(many, 2, 1, 1), new ChartScoreAggregate(one, 1, 1, 0) },
            asked.OrderByDescending(a => a.Count));
        Assert.Equal((await scores.GetChartScoreAggregates(MixEnum.Phoenix)).Where(a => a.ChartId != notAsked)
            .OrderBy(a => a.ChartId), asked.OrderBy(a => a.ChartId));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    [Trait("Verifies", "ARTIST-006")]
    public async Task OnAMixWithLettersWhoeverHasOneOnAChartCountsPassedOrNotWithAScoreOrWithout()
    {
        var (chart, other) = (await _seed.SeedChartAsync(), await _seed.SeedChartAsync());
        var (one, two) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        await HasALetterAsync(one, chart, MixEnum.XX, isBroken: false, 1_200_000);
        await HasALetterAsync(two, chart, MixEnum.XX, isBroken: true, null);
        await HasALetterAsync(two, other, MixEnum.XX, isBroken: false, null);
        await HasALetterAsync(one, other, MixEnum.Prime2, isBroken: false, null);

        var players = await ((IScoreReader)BuildRepository()).GetLegacyPlayerCounts(MixEnum.XX);

        Assert.Equal([(chart, 2), (other, 1)], players.OrderByDescending(each => each.Count).Select(each => (each.ChartId, each.Count)));
    }

    [Fact]
    public async Task LevelRangeQueryReturnsOnlyChartsWhosePhoenixMixLevelIsInRange()
    {
        var userId = await _seed.SeedUserAsync();
        var chart13 = await _seed.SeedPhoenixChartAsync(level: 13);
        var chart15 = await _seed.SeedPhoenixChartAsync(level: 15);
        var chart17 = await _seed.SeedPhoenixChartAsync(level: 17);

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(chart13, PhoenixScore.From(900000), PhoenixPlate.MarvelousGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(chart15, PhoenixScore.From(920000), PhoenixPlate.MarvelousGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(chart17, PhoenixScore.From(940000), PhoenixPlate.MarvelousGame, false, RecordedAt));

        var inRange = (await BuildRepository().GetRecordedScores(
            MixEnum.Phoenix, new[] { userId }, ChartType.Single, 14, 16, CancellationToken.None)).ToList();

        Assert.Single(inRange);
        Assert.Equal(chart15, inRange[0].ChartId);
    }

    [Fact]
    public async Task LevelRangeQueryFiltersByChartType()
    {
        var userId = await _seed.SeedUserAsync();
        var singleChart = await _seed.SeedPhoenixChartAsync(level: 15, type: "Single");
        var doubleChart = await _seed.SeedPhoenixChartAsync(level: 15, type: "Double");

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(singleChart, PhoenixScore.From(900000), PhoenixPlate.SuperbGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(doubleChart, PhoenixScore.From(900000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var singles = (await BuildRepository().GetRecordedScores(
            MixEnum.Phoenix, new[] { userId }, ChartType.Single, 15, 15, CancellationToken.None)).ToList();

        Assert.Single(singles);
        Assert.Equal(singleChart, singles[0].ChartId);
    }

    [Fact]
    public async Task LevelRangeQueryReturnsOnlyScoresForTheRequestedUserIds()
    {
        var requested = await _seed.SeedUserAsync();
        var unrequested = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(level: 15, type: "Single");

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, requested,
            new RecordedPhoenixScore(chart, PhoenixScore.From(900000), PhoenixPlate.MarvelousGame, false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, unrequested,
            new RecordedPhoenixScore(chart, PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var scores = (await BuildRepository().GetRecordedScores(
            MixEnum.Phoenix, new[] { requested }, ChartType.Single, 15, 15, CancellationToken.None)).ToList();

        Assert.Single(scores);
        Assert.Equal(900000, (int)scores[0].Score!.Value);
        Assert.Equal(PhoenixPlate.MarvelousGame, scores[0].Plate);
    }

    [Fact]
    [Trait("Verifies", "BEST-001")]
    public async Task UpdateBestAttemptKeepsSeparateRowsPerMixForTheSameUserAndChart()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();

        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(900000), PhoenixPlate.TalentedGame, IsBroken: false, RecordedAt));
        await writer.UpdateBestAttempt(MixEnum.Phoenix2, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(990000), PhoenixPlate.PerfectGame, IsBroken: false, RecordedAt));

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var rows = await ctx.Set<PhoenixRecordEntity>()
                .Where(r => r.UserId == userId && r.ChartId == chartId)
                .ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.Single(rows, r => r.MixId == MixIds.Phoenix);
            Assert.Single(rows, r => r.MixId == MixIds.Phoenix2);
        }

        var reader = BuildRepository();
        var phoenixScores = (await reader.GetRecordedScores(MixEnum.Phoenix, userId)).ToList();
        var phoenix2Scores = (await reader.GetRecordedScores(MixEnum.Phoenix2, userId)).ToList();

        Assert.Single(phoenixScores);
        Assert.Equal(900000, (int)phoenixScores[0].Score!.Value);
        Assert.Equal(PhoenixPlate.TalentedGame, phoenixScores[0].Plate);
        Assert.Single(phoenix2Scores);
        Assert.Equal(990000, (int)phoenix2Scores[0].Score!.Value);
        Assert.Equal(PhoenixPlate.PerfectGame, phoenix2Scores[0].Plate);
    }

    [Fact]
    public async Task RecordedScoresForChartCarrySourceAndJudgementsForEveryPlayerOnIt()
    {
        var first = await _seed.SeedUserAsync();
        var second = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        var other = await _seed.SeedPhoenixChartAsync(21);
        var writer = BuildRepository();
        await writer.UpdateBestAttempt(MixEnum.Phoenix, first, new RecordedPhoenixScore(chart,
            PhoenixScore.From(987654), PhoenixPlate.SuperbGame, false, RecordedAt, "officialImport",
            new JudgementCounts(700, 20, 5, 1, 2, 640)));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, second, new RecordedPhoenixScore(chart,
            PhoenixScore.From(900000), PhoenixPlate.FairGame, false, RecordedAt, "manual"));
        await writer.UpdateBestAttempt(MixEnum.Phoenix, first, new RecordedPhoenixScore(other,
            PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, RecordedAt, "officialImport"));

        var rows = (await BuildRepository().GetRecordedScoresForChart(MixEnum.Phoenix, chart)).ToArray();

        Assert.Equal(2, rows.Length);
        var verified = rows.Single(r => r.UserId == first).Record;
        Assert.Equal("officialImport", verified.Source);
        Assert.Equal(700, verified.Judgements!.Perfects);
        Assert.Equal(640, verified.Judgements.MaxCombo);
        var typed = rows.Single(r => r.UserId == second).Record;
        Assert.Equal("manual", typed.Source);
        Assert.Null(typed.Judgements);
        Assert.Empty(await BuildRepository().GetRecordedScoresForChart(MixEnum.Phoenix2, chart));
    }
}
