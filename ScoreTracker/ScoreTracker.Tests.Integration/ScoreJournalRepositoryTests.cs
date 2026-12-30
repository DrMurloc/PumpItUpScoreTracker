using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ScoreJournalRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public ScoreJournalRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFScoreJournalRepository BuildRepository() => new(_fixture.DbContextFactory);

    [Fact]
    [Trait("Verifies", "UNDO-003")]
    public async Task SessionGroupsPageNewestFirstWithPreCaptureRowsGroupedByDay()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var oldSession = Guid.NewGuid();
        var newSession = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddDays(-2), 900000, sessionId: null),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartA, Now.AddDays(-1), 920000, sessionId: oldSession),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddMinutes(-5), 910000, sessionId: newSession),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartA, Now, 950000, sessionId: newSession), CancellationToken.None);

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 2, before: null,
            CancellationToken.None);

        Assert.Equal(3, total);
        Assert.Equal(2, groups.Count);
        Assert.Equal(newSession, groups[0].SessionId);
        Assert.Equal(2, groups[0].Rows.Count);
        Assert.Equal(oldSession, groups[1].SessionId);

        var (_, secondPage) = await repo.GetSessionGroups(userId, page: 2, pageSize: 2, before: null,
            CancellationToken.None);
        var legacy = Assert.Single(secondPage);
        Assert.Null(legacy.SessionId);
        Assert.NotNull(legacy.Day);
        Assert.Single(legacy.Rows);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-005")]
    public async Task AppendRoundTripsTheJudgementBreakdown()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var judgements = new JudgementCounts(939, 6, 2, 2, 1);
        await repo.Append(Entry(userId, chartId, Now.AddMinutes(-1), 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chartId, Now, 991725) with { Judgements = judgements },
            CancellationToken.None);

        var history = await repo.GetChartHistories(userId, new[] { chartId }, CancellationToken.None);

        Assert.Equal(2, history.Count);
        Assert.Null(history[0].Judgements);
        Assert.Equal(judgements, history[1].Judgements);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-010")]
    public async Task ChartHistoriesReturnRowsOldestFirstForTheRequestedChartsOnly()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddDays(-1), 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chartA, Now, 950000), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now, 800000), CancellationToken.None);

        var history = await repo.GetChartHistories(userId, new[] { chartA },
            CancellationToken.None);

        Assert.Equal(2, history.Count);
        Assert.True(history[0].OccurredAt < history[1].OccurredAt);
        Assert.All(history, h => Assert.Equal(chartA, h.ChartId));
    }

    [Fact]
    public async Task GroupsInterleaveAcrossMixesNewestFirstEachCarryingItsMix()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var phoenixSession = Guid.NewGuid();
        var phoenix2Session = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddHours(-3), 900000, sessionId: phoenixSession),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddHours(-2), 910000, sessionId: phoenix2Session,
            mix: MixEnum.Phoenix2), CancellationToken.None);
        await repo.Append(Entry(userId, chartA, Now.AddDays(-5), 880000), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddDays(-5).AddHours(1), 885000, mix: MixEnum.Phoenix2),
            CancellationToken.None);

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 10, before: null,
            CancellationToken.None);

        Assert.Equal(4, total);
        Assert.Equal(phoenix2Session, groups[0].SessionId);
        Assert.Equal(MixEnum.Phoenix2, groups[0].Mix);
        Assert.Equal(phoenixSession, groups[1].SessionId);
        Assert.Equal(MixEnum.Phoenix, groups[1].Mix);
        Assert.Null(groups[2].SessionId);
        Assert.Equal(MixEnum.Phoenix2, groups[2].Mix);
        Assert.Single(groups[2].Rows);
        Assert.Null(groups[3].SessionId);
        Assert.Equal(MixEnum.Phoenix, groups[3].Mix);
        Assert.Single(groups[3].Rows);
    }

    [Fact]
    [Trait("Verifies", "UNDO-004")]
    public async Task ImportsRunWithinEightHoursOfEachOtherPageAsOneSessionCarryingEveryId()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var imports = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var lastNight = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddHours(-2), 900000, imports[0], MixEnum.Phoenix2),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddHours(-1), 910000, imports[1], MixEnum.Phoenix2),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartA, Now, 950000, imports[2], MixEnum.Phoenix2), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddHours(-12), 880000, lastNight, MixEnum.Phoenix2),
            CancellationToken.None);
        await Imported(imports[0], userId, Now.AddHours(-2), MixEnum.Phoenix2);
        await Imported(imports[1], userId, Now.AddHours(-1), MixEnum.Phoenix2);
        await Imported(imports[2], userId, Now, MixEnum.Phoenix2);
        await Imported(lastNight, userId, Now.AddHours(-12), MixEnum.Phoenix2);

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 1, before: null,
            CancellationToken.None);

        Assert.Equal(2, total);
        var tonight = Assert.Single(groups);
        Assert.Equal(imports[2], tonight.SessionId);
        Assert.Equal(imports, tonight.SessionIds);
        Assert.Equal(3, tonight.Rows.Count);

        var (_, secondPage) = await repo.GetSessionGroups(userId, page: 2, pageSize: 1, before: null,
            CancellationToken.None);
        Assert.Equal(lastNight, Assert.Single(secondPage).SessionId);
    }

    [Fact]
    public async Task AnImportCarryingAnOldDatedPlayPullsNoOtherNightIn()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var tonight = Guid.NewGuid();
        var tenDaysAgo = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddDays(-27), 400000, tonight, isBroken: true),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now, 950000, tonight), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now.AddDays(-10), 900000, tenDaysAgo), CancellationToken.None);
        await Imported(tonight, userId, Now);
        await Imported(tenDaysAgo, userId, Now.AddDays(-10));

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 10, before: null,
            CancellationToken.None);

        Assert.Equal(2, total);
        Assert.Equal(tonight, groups[0].SessionId);
        Assert.Equal(2, groups[0].Rows.Count);
        Assert.Equal(tenDaysAgo, groups[1].SessionId);
    }

    [Fact]
    [Trait("Verifies", "UNDO-004")]
    public async Task AStoredSessionWithNoImportTimeIsNeverGrouped()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddMinutes(-30), 900000, Guid.NewGuid()),
            CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now, 910000, Guid.NewGuid()), CancellationToken.None);

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 10, before: null,
            CancellationToken.None);

        Assert.Equal(2, total);
        Assert.All(groups, g => Assert.Single(g.SessionIds));
    }

    [Fact]
    [Trait("Verifies", "UNDO-004")]
    public async Task APreCaptureDayNeverGroupsWithTheImportAfterIt()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var session = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now.AddHours(-3), 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now, 910000, session), CancellationToken.None);
        await Imported(session, userId, Now);

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 10, before: null,
            CancellationToken.None);

        Assert.Equal(2, total);
        Assert.Equal(session, groups[0].SessionId);
        Assert.Null(groups[1].SessionId);
        Assert.NotNull(groups[1].Day);
    }

    [Fact]
    public async Task TheBeforeFilterTestsASessionsLastPlay()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var midnight = new DateTimeOffset(2026, 4, 30, 0, 0, 0, TimeSpan.Zero);
        var beforeMidnight = Guid.NewGuid();
        var afterMidnight = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chart, midnight.AddHours(-1), 900000, beforeMidnight),
            CancellationToken.None);
        await repo.Append(Entry(userId, chart, midnight.AddHours(1), 910000, afterMidnight),
            CancellationToken.None);
        await Imported(beforeMidnight, userId, midnight.AddHours(-1));
        await Imported(afterMidnight, userId, midnight.AddHours(1));

        var (total, groups) = await repo.GetSessionGroups(userId, page: 1, pageSize: 10, before: midnight,
            CancellationToken.None);

        Assert.Equal(0, total);
        Assert.Empty(groups);
    }

    [Fact]
    public async Task AnyStoredIdFindsItsSessionFromAnywhereInTheHistory()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var oldNight = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var oldStart = Now.AddDays(-20);
        await repo.Append(Entry(userId, chart, oldStart, 880000, oldNight[0]), CancellationToken.None);
        await repo.Append(Entry(userId, chart, oldStart.AddMinutes(45), 890000, oldNight[1]),
            CancellationToken.None);
        await Imported(oldNight[0], userId, oldStart);
        await Imported(oldNight[1], userId, oldStart.AddMinutes(45));
        for (var day = 1; day <= 12; day++)
        {
            var later = Guid.NewGuid();
            await repo.Append(Entry(userId, chart, oldStart.AddDays(day), 890000 + day * 1000, later),
                CancellationToken.None);
            await Imported(later, userId, oldStart.AddDays(day));
        }

        var found = await repo.GetSessionGroupContaining(userId, oldNight[0], CancellationToken.None);
        var missing = await repo.GetSessionGroupContaining(userId, Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal(oldNight[1], found!.SessionId);
        Assert.Equal(oldNight, found.SessionIds);
        Assert.Equal(2, found.Rows.Count);
        Assert.Null(missing);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public async Task TheLatestSessionOfAMixIsTheFirstTheFeedHasOfItWhateverWasPlayedSince()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var night = new[] { Guid.NewGuid(), Guid.NewGuid() };
        await repo.Append(Entry(userId, chart, Now.AddDays(-9), 870000, Guid.NewGuid()) with { Mix = MixEnum.Phoenix2 }, CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now.AddDays(-5), 880000, night[0]) with { Mix = MixEnum.Phoenix2 }, CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now.AddDays(-5).AddMinutes(45), 890000, night[1]) with { Mix = MixEnum.Phoenix2 }, CancellationToken.None);
        await Imported(night[0], userId, Now.AddDays(-5), MixEnum.Phoenix2);
        await Imported(night[1], userId, Now.AddDays(-5).AddMinutes(45), MixEnum.Phoenix2);
        await repo.Append(Entry(userId, chart, Now, 900000, Guid.NewGuid()), CancellationToken.None);

        var latest = await repo.GetLatestSessionGroup(userId, MixEnum.Phoenix2, CancellationToken.None);
        var (_, feed) = await repo.GetSessionGroups(userId, 1, 10, null, CancellationToken.None);

        var inTheFeed = feed.First(group => group.Mix == MixEnum.Phoenix2);
        Assert.Equal((night[1], 2), (latest!.SessionId, latest.Rows.Count));
        Assert.Equal((inTheFeed.SessionId, inTheFeed.Rows.Count), (latest.SessionId, latest.Rows.Count));
        Assert.Equal(inTheFeed.SessionIds, latest.SessionIds);
        Assert.Null(await repo.GetLatestSessionGroup(userId, MixEnum.Rise, CancellationToken.None));
    }

    private Task Imported(Guid sessionId, Guid userId, DateTimeOffset startedAt, MixEnum mix = MixEnum.Phoenix)
    {
        return new EFScoreSessionRepository(_fixture.DbContextFactory).Open(sessionId, userId, mix,
            ScoreJournalEntry.OfficialImportSource, null, null, startedAt, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-014")]
    [Trait("Verifies", "HISTORY-001")]
    public async Task ReimportingTheSameWindowLeavesOneRowPerPlay()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var plays = new[]
        {
            Observation(userId, chart, Now.AddMinutes(-10), 880000),
            Observation(userId, chart, Now.AddMinutes(-5), 910000)
        };

        await repo.AppendObservations(plays, CancellationToken.None);
        await repo.AppendObservations(plays, CancellationToken.None);

        var history = await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None);
        Assert.Equal(2, history.Count);
        Assert.All(history, r => Assert.False(r.IsBest));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task TheBestRaisesTheObservationOfTheSamePlayInsteadOfDuplicatingIt()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var playedAt = Now.AddMinutes(-5);
        var sessionId = Guid.NewGuid();

        await repo.AppendObservations(new[] { Observation(userId, chart, playedAt, 910000) },
            CancellationToken.None);
        await repo.Append(Entry(userId, chart, playedAt, 910000, sessionId), CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart },
            CancellationToken.None));
        Assert.True(row.IsBest);
        Assert.Equal(sessionId, row.SessionId);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task ABestLandingOnAnotherPlaysKeyLeavesThatPlayAlone()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var firstAttempt = Now.AddDays(-2);

        await repo.Append(Entry(userId, chart, firstAttempt, 900931, isBroken: true), CancellationToken.None);
        await repo.Append(Entry(userId, chart, firstAttempt, 955291), CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.True(row.IsBroken);
        Assert.Equal((PhoenixScore)900931, row.Score);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task ABestLandingOnAStageBreaksKeyLeavesTheStageBreakAlone()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();

        await repo.AppendObservations(new[] { StageBreak(userId, chart, Now, new JudgementCounts(244, 5, 2, 1, 110)) },
            CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now, 955291, mix: MixEnum.Phoenix2), CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.True(row.IsStageBroken);
        Assert.False(row.IsBest);
        Assert.Null(row.Score);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task AppendReportsWhenAnotherPlayHoldsTheTime()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var firstPlay = Now.AddDays(-6);

        Assert.Equal(JournalAppend.Written,
            await repo.Append(Entry(userId, chart, firstPlay, 983934), CancellationToken.None));
        Assert.Equal(JournalAppend.Written,
            await repo.Append(Entry(userId, chart, firstPlay, 983934), CancellationToken.None));
        Assert.Equal(JournalAppend.TimeHeldByAnotherPlay,
            await repo.Append(Entry(userId, chart, firstPlay, 999283), CancellationToken.None));

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.Equal(983934, (int)row.Score!.Value);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task AnObservationNeverDemotesAPlayAlreadyRecordedAsTheBest()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var playedAt = Now.AddMinutes(-5);

        await repo.Append(Entry(userId, chart, playedAt, 910000), CancellationToken.None);
        await repo.AppendObservations(new[] { Observation(userId, chart, playedAt, 910000) },
            CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart },
            CancellationToken.None));
        Assert.True(row.IsBest);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-004")]
    public async Task AStageBreakRoundTripsFlaggedScorelessAndNeverBest()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var judgements = new JudgementCounts(134, 2, 0, 0, 70);

        await repo.AppendObservations(new[] { StageBreak(userId, chart, Now, judgements) },
            CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.True(row.IsStageBroken);
        Assert.True(row.IsBroken);
        Assert.False(row.IsBest);
        Assert.Null(row.Score);
        Assert.Null(row.Plate);
        Assert.Equal(judgements, row.Judgements);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-003")]
    public async Task TheJudgedTwinOfAStageBreakWinsWhicheverOrderTheTwoArrive()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var judgements = new JudgementCounts(334, 7, 0, 0, 60);
        var fromList = StageBreak(userId, chart, Now, null);
        var fromWindow = StageBreak(userId, chart, Now, judgements);

        await repo.AppendObservations(new[] { fromList, fromWindow }, CancellationToken.None);
        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.Equal(judgements, row.Judgements);

        var later = await _seed.SeedChartAsync();
        await repo.AppendObservations(new[] { StageBreak(userId, later, Now, null) }, CancellationToken.None);
        await repo.AppendObservations(new[] { StageBreak(userId, later, Now, judgements) }, CancellationToken.None);
        var filled = Assert.Single(await repo.GetChartHistories(userId, new[] { later }, CancellationToken.None));
        Assert.Equal(judgements, filled.Judgements);
        Assert.True(filled.IsStageBroken);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-003")]
    public async Task AStageBreaksJudgementsNeverFillAnUnjudgedBestAtTheSameKey()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();

        await repo.Append(Entry(userId, chart, Now, 955291, mix: MixEnum.Phoenix2), CancellationToken.None);
        await repo.AppendObservations(
            new[]
            {
                StageBreak(userId, chart, Now, new JudgementCounts(806, 1, 0, 0, 4)) with
                {
                    Cause = new StageBreakCause(true, null, PhoenixLetterGrade.SSSPlus)
                }
            }, CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.False(row.IsStageBroken);
        Assert.Null(row.Judgements);
        Assert.False(row.Cause.IsNonLifebarBreak);
        Assert.Null(row.Cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-003")]
    public async Task TheCauseRoundTripsWithTheJudgementsOnTheFillIn()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();

        await repo.AppendObservations(new[] { StageBreak(userId, chart, Now, null) }, CancellationToken.None);
        await repo.AppendObservations(
            new[]
            {
                StageBreak(userId, chart, Now, new JudgementCounts(806, 1, 0, 0, 4)) with
                {
                    Cause = new StageBreakCause(true, null, PhoenixLetterGrade.SSSPlus)
                }
            }, CancellationToken.None);

        var row = Assert.Single(await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None));
        Assert.True(row.IsStageBroken);
        Assert.True(row.Cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, row.Cause.PassGrade);
    }

    [Fact]
    public async Task JudgedStageBreaksReadsOnlyStageBreaks()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();

        await repo.AppendObservations(new[]
        {
            Observation(userId, chart, Now.AddMinutes(-1), 910000) with
            {
                Judgements = new JudgementCounts(900, 40, 5, 2, 3)
            },
            StageBreak(userId, chart, Now, new JudgementCounts(806, 1, 0, 0, 4))
        }, CancellationToken.None);

        var rows = await repo.GetJudgedStageBreaks(userId, MixEnum.Phoenix2, CancellationToken.None);

        var row = Assert.Single(rows);
        Assert.True(row.IsStageBroken);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public async Task TheComboRoundTripsWithTheBreakdownOnBothWritePaths()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var judgements = new JudgementCounts(939, 6, 2, 2, 1, 947);

        await repo.Append(Entry(userId, chart, Now.AddMinutes(-1), 991725) with { Judgements = judgements },
            CancellationToken.None);
        await repo.AppendObservations(new[] { Observation(userId, chart, Now, 990000) with { Judgements = judgements } },
            CancellationToken.None);

        var history = await repo.GetChartHistories(userId, new[] { chart }, CancellationToken.None);
        Assert.Equal(2, history.Count);
        Assert.All(history, h => Assert.Equal(947, h.Judgements!.MaxCombo));
    }

    private static ScoreJournalEntry Observation(Guid userId, Guid chartId, DateTimeOffset at, int score)
    {
        return Entry(userId, chartId, at, score) with { IsBest = false };
    }

    private static ScoreJournalEntry StageBreak(Guid userId, Guid chartId, DateTimeOffset at,
        JudgementCounts? judgements)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.OfficialImportSource, userId, chartId, null, null,
            true, MixEnum.Phoenix2, null, judgements, false, IsStageBroken: true);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-006")]
    public async Task JournalPageWalksNewestFirstWithoutRepeatingAcrossTheBoundary()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        for (var i = 0; i < 5; i++)
            await repo.Append(Entry(userId, chart, Now.AddMinutes(-i), 900000 + i), CancellationToken.None);

        var first = await repo.GetJournalPage(userId, MixEnum.Phoenix, null, null, null, 2,
            CancellationToken.None);
        var last = first[^1];
        var second = await repo.GetJournalPage(userId, MixEnum.Phoenix, last.OccurredAt, last.ChartId, null, 2,
            CancellationToken.None);

        Assert.Equal(2, first.Count);
        Assert.Equal(Now, first[0].OccurredAt);
        Assert.Equal(2, second.Count);
        Assert.All(second, e => Assert.True(e.OccurredAt < last.OccurredAt));
        Assert.Empty(first.Select(e => e.OccurredAt).Intersect(second.Select(e => e.OccurredAt)));
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-006")]
    public async Task RowsSharingAnInstantAreSeparatedByTheChartIdTiebreaker()
    {
        var userId = await _seed.SeedUserAsync();
        var chartA = await _seed.SeedChartAsync();
        var chartB = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chartA, Now, 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chartB, Now, 910000), CancellationToken.None);

        var first = await repo.GetJournalPage(userId, MixEnum.Phoenix, null, null, null, 1,
            CancellationToken.None);
        var second = await repo.GetJournalPage(userId, MixEnum.Phoenix, first[0].OccurredAt, first[0].ChartId,
            null, 5, CancellationToken.None);

        Assert.Single(second);
        Assert.NotEqual(first[0].ChartId, second[0].ChartId);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-006")]
    public async Task JournalPageIsScopedToOneMixAndHonoursSince()
    {
        var userId = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.Append(Entry(userId, chart, Now.AddDays(-10), 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now, 950000), CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now, 960000, mix: MixEnum.Phoenix2), CancellationToken.None);

        var phoenix = await repo.GetJournalPage(userId, MixEnum.Phoenix, null, null, Now.AddDays(-1), 50,
            CancellationToken.None);

        Assert.Single(phoenix);
        Assert.All(phoenix, e => Assert.Equal(MixEnum.Phoenix, e.Mix));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-017")]
    public async Task TheLimboBoardTakesEachPlayersLowestPassAscending()
    {
        var low = await _seed.SeedUserAsync("LOWBALLER");
        var higher = await _seed.SeedUserAsync("TRIER");
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.Append(Entry(low, chart, Now.AddDays(-3), 962000), CancellationToken.None);
        await repo.AppendObservations(new[] { Entry(low, chart, Now.AddDays(-1), 312004) },
            CancellationToken.None);
        await repo.Append(Entry(higher, chart, Now, 640500), CancellationToken.None);

        var board = await repo.GetLowestPassingPlays(MixEnum.Phoenix, chart, 100, CancellationToken.None);

        Assert.Equal(2, board.Count);
        Assert.Equal(312004, (int)board[0].Score);
        Assert.Equal("LOWBALLER", board[0].UserName.ToString());
        Assert.Equal(640500, (int)board[1].Score);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-017")]
    public async Task TheLimboBoardExcludesBreaksAndPrivatePlayers()
    {
        var hidden = await _seed.SeedUserAsync("HIDDEN", isPublic: false);
        var breaker = await _seed.SeedUserAsync("BREAKER");
        var clearer = await _seed.SeedUserAsync("CLEARER");
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.AppendObservations(new[] { Entry(hidden, chart, Now, 120000) }, CancellationToken.None);
        await repo.AppendObservations(new[] { Entry(breaker, chart, Now, 140000, isBroken: true) },
            CancellationToken.None);
        await repo.AppendObservations(new[] { Entry(clearer, chart, Now, 480000) }, CancellationToken.None);

        var board = await repo.GetLowestPassingPlays(MixEnum.Phoenix, chart, 100, CancellationToken.None);

        var only = Assert.Single(board);
        Assert.Equal("CLEARER", only.UserName.ToString());
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-017")]
    [Trait("Verifies", "CHARTLB-019")]
    public async Task TheLimboBoardIsMixScopedAndCapped()
    {
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        foreach (var score in new[] { 500000, 400000, 300000 })
            await repo.AppendObservations(
                new[] { Entry(await _seed.SeedUserAsync(), chart, Now, score) }, CancellationToken.None);
        await repo.AppendObservations(
            new[] { Entry(await _seed.SeedUserAsync(), chart, Now, 100000, mix: MixEnum.Phoenix2) },
            CancellationToken.None);

        var capped = await repo.GetLowestPassingPlays(MixEnum.Phoenix, chart, 2, CancellationToken.None);
        var otherMix = await repo.GetLowestPassingPlays(MixEnum.Phoenix2, chart, 100, CancellationToken.None);

        Assert.Equal(new[] { 300000, 400000 }, capped.Select(r => (int)r.Score).ToArray());
        Assert.Equal(100000, (int)Assert.Single(otherMix).Score);
    }

    [Fact]
    public async Task ChartPlayCountsGroupPerChartWithinTheMix()
    {
        var userId = await _seed.SeedUserAsync();
        var stranger = await _seed.SeedUserAsync();
        var played = await _seed.SeedChartAsync();
        var once = await _seed.SeedChartAsync();
        var untouched = await _seed.SeedChartAsync();
        var repo = BuildRepository();

        await repo.Append(Entry(userId, played, Now.AddDays(-2), 900000, mix: MixEnum.Phoenix2),
            CancellationToken.None);
        await repo.Append(Entry(userId, played, Now.AddDays(-1), 920000, mix: MixEnum.Phoenix2),
            CancellationToken.None);
        await repo.Append(Entry(userId, played, Now, 950000, mix: MixEnum.Phoenix2), CancellationToken.None);
        await repo.Append(Entry(userId, once, Now, 910000, mix: MixEnum.Phoenix2), CancellationToken.None);
        await repo.Append(Entry(userId, played, Now, 880000), CancellationToken.None);
        await repo.Append(Entry(stranger, played, Now, 870000, mix: MixEnum.Phoenix2), CancellationToken.None);

        var counts = await repo.GetChartPlayCounts(userId, MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(3, counts[played]);
        Assert.Equal(1, counts[once]);
        Assert.DoesNotContain(untouched, counts.Keys);
        Assert.Equal(2, counts.Count);
    }

    [Fact]
    public async Task JudgedPlaysListJudgementCarryingScreensNewestFirstWithStageBreaksOut()
    {
        var userId = await _seed.SeedUserAsync();
        var stranger = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        var judgements = new JudgementCounts(900, 50, 10, 5, 35, 300);
        await repo.Append(Entry(userId, chart, Now.AddMinutes(-30), 900000), CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now.AddMinutes(-20), 480000, isBroken: true)
            with { Judgements = judgements }, CancellationToken.None);
        await repo.AppendObservations(new[]
        {
            Entry(userId, chart, Now.AddMinutes(-10), 0, isBroken: true)
                with { Judgements = new JudgementCounts(100, 5, 1, 0, 2), IsStageBroken = true, IsBest = false }
        }, CancellationToken.None);
        await repo.Append(Entry(userId, chart, Now, 960000) with { Judgements = judgements },
            CancellationToken.None);
        await repo.Append(Entry(stranger, chart, Now, 970000) with { Judgements = judgements },
            CancellationToken.None);

        var plays = await repo.GetJudgedPlays(userId, MixEnum.Phoenix, 10, CancellationToken.None);

        Assert.Equal(2, plays.Count);
        Assert.Equal(960000, (int)plays[0].Score!.Value);
        Assert.NotNull(plays[0].Judgements);
        Assert.True(plays[1].IsBroken);
        Assert.False(plays[1].IsStageBroken);
        Assert.All(plays, p => Assert.Equal(userId, p.UserId));

        var capped = await repo.GetJudgedPlays(userId, MixEnum.Phoenix, 1, CancellationToken.None);
        Assert.Equal(960000, (int)Assert.Single(capped).Score!.Value);
    }

    [Fact]
    public async Task ChartStageBreaksComeBackAcrossPlayersJudgedOnlyRightMixOnly()
    {
        var userA = await _seed.SeedUserAsync();
        var userB = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedChartAsync();
        var otherChart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.AppendObservations(new[]
        {
            Entry(userA, chartId, Now, 0, isBroken: true, mix: MixEnum.Phoenix2) with
            {
                IsStageBroken = true, IsBest = false,
                Judgements = new JudgementCounts(700, 2, 0, 0, 1),
                Cause = new StageBreakCause(true, null, null)
            },
            Entry(userB, chartId, Now.AddMinutes(1), 0, isBroken: true, mix: MixEnum.Phoenix2) with
            {
                IsStageBroken = true, IsBest = false,
                Judgements = new JudgementCounts(100, 0, 0, 5, 20)
            },
            Entry(userB, chartId, Now.AddMinutes(2), 0, isBroken: true, mix: MixEnum.Phoenix2) with
            {
                IsStageBroken = true, IsBest = false
            },
            Entry(userB, chartId, Now.AddMinutes(3), 950000, mix: MixEnum.Phoenix2) with
            {
                IsBest = false, Judgements = new JudgementCounts(800, 0, 0, 0, 0)
            },
            Entry(userB, otherChart, Now.AddMinutes(4), 0, isBroken: true, mix: MixEnum.Phoenix2) with
            {
                IsStageBroken = true, IsBest = false,
                Judgements = new JudgementCounts(50, 0, 0, 0, 0)
            },
            Entry(userB, chartId, Now.AddMinutes(5), 0, isBroken: true) with
            {
                IsStageBroken = true, IsBest = false,
                Judgements = new JudgementCounts(60, 0, 0, 0, 0)
            },
            Entry(userA, chartId, Now.AddMinutes(6), 400000, isBroken: true, mix: MixEnum.Phoenix2) with
            {
                IsBest = false, Judgements = new JudgementCounts(700, 50, 30, 20, 100)
            }
        }, CancellationToken.None);

        var read = await repo.GetChartStageBreaks(MixEnum.Phoenix2, chartId, CancellationToken.None);
        var rows = read.Rows;

        Assert.Equal(1, read.Unplaced);
        Assert.Equal(1, read.FinishedFails);
        Assert.Equal(2, rows.Count);
        var passRow = Assert.Single(rows, r => r.IsNonLifebarBreak);
        Assert.Equal(userA, passRow.UserId);
        Assert.Equal(703, passRow.Judgements.NoteCount);
        Assert.Equal(Now, passRow.OccurredAt);
        var lifeRow = Assert.Single(rows, r => !r.IsNonLifebarBreak);
        Assert.Equal(125, lifeRow.Judgements.NoteCount);
    }

    [Fact]
    public async Task APlayerHasPlayedAChartOnceAPlayOfItIsKeptOnAnyMix()
    {
        var player = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        var chart = await _seed.SeedChartAsync();
        var repo = BuildRepository();
        await repo.AppendObservations(new[]
        {
            Entry(player, chart, Now, 0, isBroken: true) with { IsStageBroken = true, IsBest = false },
            Entry(somebodyElse, await _seed.SeedChartAsync(), Now, 950000, mix: MixEnum.Phoenix2)
        }, CancellationToken.None);

        Assert.True(await repo.HasPlayed(player, chart, CancellationToken.None));
        Assert.False(await repo.HasPlayed(somebodyElse, chart, CancellationToken.None));
    }

    private static ScoreJournalEntry Entry(Guid userId, Guid chartId, DateTimeOffset at, int score,
        Guid? sessionId = null, MixEnum mix = MixEnum.Phoenix, bool isBroken = false)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.ManualSource, userId, chartId,
            PhoenixScore.From(score), isBroken ? null : PhoenixPlate.FairGame, isBroken, mix, sessionId);
    }
}
