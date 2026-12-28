using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class SessionHistoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly JudgementCounts Judged = new(900, 40, 5, 2, 3);

    private readonly EFChartRepository _charts;
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private Guid _player;

    public SessionHistoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        _charts = new EFChartRepository(new MemoryCache(new MemoryCacheOptions()), fixture.DbContextFactory);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _player = await _seed.SeedUserAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private GetSessionHistoryHandler History(IDbContextFactory<ChartAttemptDbContext> database)
    {
        return new GetSessionHistoryHandler(new EFScoreJournalRepository(database),
            new EFScoreSessionRepository(database), _charts,
            new UserAccessService(Mock.Of<ICurrentUserAccessor>(),
                new EFUserRepository(database, new MemoryCache(new MemoryCacheOptions()))));
    }

    private Task<SessionHistory> HistoryOn(MixEnum mix, ReadWatch? watch = null)
    {
        return History(watch?.On(_fixture) ?? _fixture.DbContextFactory)
            .Handle(new GetSessionHistoryQuery(_player, mix), CancellationToken.None);
    }

    private async Task<IReadOnlyList<RecentSessionsPage.SessionGroup>> RecentSessions()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var scores = new EFPhoenixRecordsRepository(_fixture.DbContextFactory, cache, _charts,
            new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));
        var page = await new SessionFeedHandler(new EFScoreJournalRepository(_fixture.DbContextFactory),
                new EFUserRepository(_fixture.DbContextFactory, cache), Mock.Of<ICurrentUserAccessor>(), scores)
            .Handle(new GetRecentSessionsQuery(_player, 1, GetRecentSessionsQuery.MaxPageSize), CancellationToken.None);
        Assert.Equal(page.TotalGroups, page.Groups.Count);
        return page.Groups;
    }

    private async Task GivenAnImport(MixEnum mix, DateTimeOffset startedAt, bool hasAnArrivalTime = true,
        params ScoreJournalEntry[] plays)
    {
        var id = Guid.NewGuid();
        var sessions = new EFScoreSessionRepository(_fixture.DbContextFactory);
        if (hasAnArrivalTime)
        {
            await sessions.Open(id, _player, mix, ScoreJournalEntry.OfficialImportSource, "TAG", null, startedAt);
            await sessions.Touch(id, startedAt.AddMinutes(2), 0, 0);
        }

        await Keep(plays.Select(play => play with { Mix = mix, SessionId = id }).ToArray());
    }

    private async Task Keep(params ScoreJournalEntry[] plays)
    {
        var journal = new EFScoreJournalRepository(_fixture.DbContextFactory);
        await journal.AppendObservations(plays.Where(play => !play.IsBest).ToArray(), CancellationToken.None);
        foreach (var record in plays.Where(play => play.IsBest)) await journal.Append(record, CancellationToken.None);
    }

    private ScoreJournalEntry Record(Guid chart, DateTimeOffset at, int score, bool isBroken = false,
        PhoenixPlate plate = PhoenixPlate.FairGame)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.OfficialImportSource, _player, chart, score,
            isBroken ? null : plate, isBroken, Judgements: Judged);
    }

    private ScoreJournalEntry StageBreak(Guid chart, DateTimeOffset at)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.OfficialImportSource, _player, chart, null, null, true,
            Judgements: Judged with { MaxCombo = null }, IsBest: false, IsStageBroken: true);
    }

    private async Task<Guid[]> SeedCharts(int count)
    {
        var charts = new List<Guid>();
        for (var i = 0; i < count; i++)
        {
            charts.Add(await _seed.SeedPhoenixChartAsync(18));
            await _seed.AddToMixAsync(charts[i], TestDataSeeder.Phoenix2MixId, 18);
        }

        return charts.ToArray();
    }

    [Fact]
    [Trait("Verifies", "UNDO-004")]
    [Trait("Verifies", "HISTORY-011")]
    [Trait("Verifies", "HISTORY-012")]
    public async Task EverySessionReadsAsTheRecentSessionsHaveIt()
    {
        var charts = await SeedCharts(4);
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
        {
            var start = mix == MixEnum.Phoenix ? Evening.AddDays(-40) : Evening;
            await Keep(
                Record(charts[0], start.AddDays(-90), 880_000) with { Mix = mix },
                Record(charts[1], start.AddDays(-90).AddHours(5), 870_000, true) with { Mix = mix },
                Record(charts[0], start.AddDays(-88), 890_000) with { Mix = mix });
            await GivenAnImport(mix, start, plays: new[]
            {
                Record(charts[0], start.AddHours(-3), 910_000), StageBreak(charts[1], start.AddHours(-2)),
                Record(charts[1], start.AddHours(-1), 905_000), Record(charts[2], start.AddDays(-21), 900_000)
            });
            await GivenAnImport(mix, start.AddHours(7), plays: new[]
            {
                Record(charts[0], start.AddHours(-4), 700_000) with { IsBest = false },
                Record(charts[0], start.AddHours(6), 910_000, plate: PhoenixPlate.SuperbGame)
            });
            await GivenAnImport(mix, start.AddDays(2), plays: Record(charts[3], start.AddDays(2), 950_000));
            await GivenAnImport(mix, start.AddDays(2), false, Record(charts[2], start.AddDays(2).AddMinutes(9), 930_000));
        }

        var today = await RecentSessions();

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
        {
            var history = await HistoryOn(mix);
            var sessions = today.Where(group => group.Mix == mix && group.SessionId != null).Reverse().ToArray();
            Assert.Equal(3, sessions.Length);
            Assert.Equal(sessions.Length, history.Sessions.Count);
            Assert.All(sessions.Zip(history.Sessions.Select(session => session.Group)), each =>
            {
                Assert.Equal(each.First.SessionIds, each.Second.SessionIds);
                Assert.Equal(each.First.Rows, each.Second.Rows);
                Assert.Equal(each.First with { SessionIds = each.Second.SessionIds, Rows = each.Second.Rows },
                    each.Second);
            });
            Assert.Equal(today.Where(group => group.Mix == mix && group.SessionId == null).SelectMany(day => day.Rows),
                history.BeforeSessions!.Group.Rows);
        }
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task APassOnAnOlderMixCountsAsPassedElsewhere()
    {
        var charts = await SeedCharts(5);
        await Keep(Record(charts[0], Evening.AddDays(-9), 900_000) with { Mix = MixEnum.Phoenix },
            new ScoreJournalEntry(Evening.AddDays(-9), ScoreJournalEntry.ManualSource, _player, charts[1], null, null,
                false, MixEnum.Prime2, LegacyGrade: XXLetterGrade.A),
            Record(charts[3], Evening.AddDays(-9), 800_000, true) with { Mix = MixEnum.Phoenix },
            Record(charts[4], Evening.AddDays(-9), 900_000) with { Mix = MixEnum.Phoenix, IsBest = false });
        await new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())).SetBestAttempt(_player,
            (await _charts.GetCharts(MixEnum.Phoenix)).Single(chart => chart.Id == charts[2]) with { Mix = MixEnum.XX },
            new XXChartAttempt(XXLetterGrade.S, false, null, Evening.AddYears(-2)), Evening.AddYears(-2));
        await GivenAnImport(MixEnum.Phoenix2, Evening, plays: charts
            .Select((chart, i) => Record(chart, Evening.AddHours(-1).AddMinutes(i), 940_000)).ToArray());

        var plays = Assert.Single((await HistoryOn(MixEnum.Phoenix2)).Sessions).Group.Rows;

        Assert.Equal(charts.Take(3).Order(), plays.Where(play => play.IsReclear).Select(play => play.ChartId).Order());
    }

    [Fact]
    public async Task TheDatabaseIsAskedFourTimesHoweverManySessionsThereAre()
    {
        var charts = await SeedCharts(2);
        await HistoryOn(MixEnum.Phoenix2);
        await GivenAnImport(MixEnum.Phoenix2, Evening, plays: Record(charts[0], Evening, 900_000));
        var one = new ReadWatch();
        Assert.Single((await HistoryOn(MixEnum.Phoenix2, one)).Sessions);

        for (var day = 1; day <= 12; day++)
            await GivenAnImport(MixEnum.Phoenix2, Evening.AddDays(day), plays: charts
                .Select(chart => Record(chart, Evening.AddDays(day), 900_000 + 1_000 * day)).ToArray());
        var thirteen = new ReadWatch();
        Assert.Equal(13, (await HistoryOn(MixEnum.Phoenix2, thirteen)).Sessions.Count);

        Assert.Equal((4, 4), (one.Reads.Count, thirteen.Reads.Count));
    }
}
