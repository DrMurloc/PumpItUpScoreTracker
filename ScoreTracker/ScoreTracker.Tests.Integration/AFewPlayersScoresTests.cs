using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class AFewPlayersScoresTests : IAsyncLifetime
{
    private static readonly DateTimeOffset YearStarts = new(2026, 1, 1, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearEnds = YearStarts.AddYears(1);
    private static readonly TimeSpan OnTheOfficialSite = TimeSpan.FromHours(9);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private Guid[] _players = [];
    private Guid[] _charts = [];

    public AFewPlayersScoresTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _players = await Many(8, () => _seed.SeedUserAsync());
        _charts = await Many(40, () => _seed.SeedPhoenixChartAsync(20));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Guid[]> Many(int count, Func<Task<Guid>> seed)
    {
        var ids = new List<Guid>();
        for (var i = 0; i < count; i++) ids.Add(await seed());
        return ids.ToArray();
    }

    private EFStoredScoreReader Reader(ReadWatch? watch = null) => new(watch?.On(_fixture) ?? _fixture.DbContextFactory,
        new EFChartRepository(new MemoryCache(new MemoryCacheOptions()), _fixture.DbContextFactory));

    private static async Task<T[]> All<T>(IAsyncEnumerable<T> rows)
    {
        var all = new List<T>();
        await foreach (var row in rows) all.Add(row);
        return all.ToArray();
    }

    private static ScoreEventJournalEntity Play(Guid player, Guid chart, DateTimeOffset at, string source, int? score,
        bool isBroken = false, MixEnum mix = MixEnum.Phoenix) => new()
    {
        Id = Guid.NewGuid(), EventId = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = MixIds.For(mix),
        OccurredAt = at, Source = source, Score = score, IsBroken = isBroken
    };

    private async Task<ScoreEventJournalEntity[]> SeedPlays()
    {
        const string import = ScoreJournalEntry.OfficialImportSource;
        var plays = _players.SelectMany((player, p) => _charts.SelectMany((chart, c) =>
        {
            var before = YearStarts.AddDays(-200 + c).ToOffset(OnTheOfficialSite);
            var played = new List<ScoreEventJournalEntity>
            {
                Play(player, chart, before, ScoreJournalEntry.BackfillSource, c % 7 == 0 ? null : 800_000 + 1000 * p + c),
                Play(player, chart, before.AddDays(1), import, 810_000 + 1000 * c + p, c % 5 == 0),
                Play(player, chart, YearStarts.AddTicks(-1), "api:watcher-songlist", 700_000)
            };
            played.AddRange(Enumerable.Range(1, 3).Select(days =>
                Play(player, chart, before.AddDays(-days), ScoreJournalEntry.BackfillSource, 600_000)));
            if (p < 5) played.Add(Play(player, chart, YearStarts.AddDays(c), import, 900_000 + c));
            if (p > 3) played.Add(Play(player, chart, YearEnds.AddDays(-c - 1), import, 910_000 + c, mix: MixEnum.Phoenix2));
            return played;
        })).ToArray();
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(plays);
        await database.SaveChangesAsync();
        return plays;
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    [Trait("Verifies", "DECK-027")]
    public async Task AFewPlayersPlaysAreAllReadWithTheLastDatedOneBeforeAndTheirPassesFromBeforeWhenTheyPlayedSince()
    {
        var few = new[] { _players[0], _players[4], _players[7] };
        var phoenix = MixIds.For(MixEnum.Phoenix);
        var kept = (await SeedPlays()).Where(play => few.Contains(play.UserId)).ToArray();

        var plays = await All(Reader().GetPlaysAndTheLastDatedOnesBefore(few, [MixEnum.Phoenix, MixEnum.Phoenix2], YearStarts, YearEnds));
        var passes = await All(Reader().GetPassesBefore(few, MixEnum.Phoenix, YearStarts));

        Assert.Equal(kept.Where(p => p.OccurredAt >= YearStarts)
                .Select(p => (p.UserId, MixIds.ToEnum(p.MixId), p.ChartId, p.OccurredAt))
                .Concat(few.Select(player => (player, MixEnum.Phoenix, _charts[^1], YearStarts.AddDays(-160)))).Order(),
            plays.Select(p => (p.UserId, p.Mix, p.ChartId, p.OccurredAt)).Order());
        Assert.Equal(kept.Where(p => p.MixId == phoenix && !p.IsBroken && p.OccurredAt < YearStarts && p.UserId != _players[7])
                .GroupBy(p => (p.UserId, p.ChartId))
                .Select(p => (p.Key.UserId, p.Key.ChartId, p.Max(play => play.Score))).Order(),
            passes.Select(p => (p.UserId, p.ChartId, p.BestScore)).Order());
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public async Task AFewPlayersRecordsAreReadWithoutThoseOfASeason()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlRawAsync(@"
            INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, SeasonId, RecordedDate, Score, IsBroken)
            SELECT NEWID(), u.Id, c.Id, m.Id, s.value, '2026-10-03T12:00:00+00:00', 900000 + s.value, 0
            FROM scores.[User] u CROSS JOIN scores.Chart c CROSS JOIN scores.Mix m CROSS JOIN GENERATE_SERIES(0, 3) s");

        var records = await All(Reader().GetRecords([_players[2], _players[3]]));

        Assert.Equal(2 * _charts.Length * await database.Mix.CountAsync(), records.Length);
        Assert.Equal(records.Length, records.Select(r => (r.UserId, r.ChartId, r.Mix)).Distinct().Count());
        Assert.All(records, record => Assert.Equal(900_000, record.Score));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task RowsAreFoundInAnIndexAndFetchedAFewHundredAtATimeByTheirIds()
    {
        var kept = (await SeedPlays()).Count(p => p.UserId == _players[4]);
        Assert.InRange(kept, EFStoredScoreReader.RowsAtOnce + 1, 2 * EFStoredScoreReader.RowsAtOnce);
        var watch = new ReadWatch();

        await All(Reader(watch).GetPlaysAndTheLastDatedOnesBefore([_players[4]], [MixEnum.Phoenix, MixEnum.Phoenix2], YearStarts, YearEnds));

        Assert.Equal(3, watch.Reads.Count);
        Assert.Matches(@"^SELECT \[s\]\.\[Id\]\s+FROM", watch.Reads[0].Sql);
        Assert.All(watch.Reads.Skip(1), read => Assert.Matches(@"\[Id\] IN \(", read.Sql));
        Assert.All(watch.Reads.Skip(1), read => Assert.InRange(read.Sql.Split("@few").Length - 1, 1, EFStoredScoreReader.RowsAtOnce));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task WhoHasScoresAndWhenTheirLastWereSavedIsOneQuestion()
    {
        var (evening, removed) = (new DateTimeOffset(2026, 11, 2, 21, 0, 0, TimeSpan.Zero), Guid.NewGuid());
        var (withARecord, withPlays, onXXAlone, withNothing) = (_players[0], _players[1], _players[2], _players[3]);
        ScoreSessionEntity ASession(Guid player, DateTimeOffset lastActivity) => new()
        {
            Id = Guid.NewGuid(), UserId = player, MixId = MixIds.For(MixEnum.Phoenix2), Source = ScoreJournalEntry.OfficialImportSource,
            StartedAt = lastActivity.AddMinutes(-9), LastActivityAt = lastActivity
        };
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            database.AddRange(
                new PhoenixRecordEntity { Id = Guid.NewGuid(), UserId = withARecord, ChartId = _charts[0], MixId = MixIds.For(MixEnum.Phoenix), RecordedDate = evening },
                Play(withPlays, _charts[0], evening, ScoreJournalEntry.OfficialImportSource, 950_000, true, MixEnum.Rise),
                Play(onXXAlone, _charts[0], evening, ScoreJournalEntry.OfficialImportSource, 950_000, false, MixEnum.XX),
                Play(removed, _charts[0], evening, ScoreJournalEntry.OfficialImportSource, 950_000, false, MixEnum.Phoenix2),
                ASession(withPlays, evening.AddDays(-3)), ASession(withPlays, evening), ASession(withPlays, evening.AddDays(-1)),
                ASession(withNothing, evening));
            await database.SaveChangesAsync();
        }

        var watch = new ReadWatch();
        var lastSaves = await Reader(watch).GetLastSaves([MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise]);

        Assert.Equal(new Dictionary<Guid, DateTimeOffset?> { [withARecord] = null, [withPlays] = evening }, lastSaves);
        Assert.Single(watch.Reads);
    }
}
