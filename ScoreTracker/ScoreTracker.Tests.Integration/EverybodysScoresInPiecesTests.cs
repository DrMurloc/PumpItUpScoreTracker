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
public sealed class EverybodysScoresInPiecesTests : IAsyncLifetime
{
    private static readonly DateTimeOffset YearStarts = new(2026, 1, 1, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearEnds = YearStarts.AddYears(1);
    private static readonly TimeSpan OnTheOfficialSite = TimeSpan.FromHours(9);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private Guid[] _players = [];
    private Guid[] _charts = [];

    public EverybodysScoresInPiecesTests(SqlServerFixture fixture)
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
    [Trait("Verifies", "DECK-005")]
    public async Task ThePiecesOfTheJournalAddUpToAllOfIt()
    {
        var kept = await SeedPlays();
        var phoenix = MixIds.For(MixEnum.Phoenix);

        var plays = await All(Reader().GetPlays(new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, YearStarts, YearEnds));
        var passes = await All(Reader().GetPassesBefore(MixEnum.Phoenix, YearStarts));
        var last = await Reader().GetLastDatedPlaysBefore(MixEnum.Phoenix, YearStarts);

        Assert.Equal(kept.Where(p => p.OccurredAt >= YearStarts)
                .Select(p => (p.UserId, MixIds.ToEnum(p.MixId), p.ChartId, p.OccurredAt)).Order(),
            plays.Select(p => (p.UserId, p.Mix, p.ChartId, p.OccurredAt)).Order());
        Assert.Equal(kept.Where(p => p.MixId == phoenix && !p.IsBroken && p.OccurredAt < YearStarts
                                     && _players.Take(5).Contains(p.UserId))
                .GroupBy(p => (p.UserId, p.ChartId))
                .Select(p => (p.Key.UserId, p.Key.ChartId, p.Max(play => play.Score))).Order(),
            passes.Select(p => (p.UserId, p.ChartId, p.BestScore)).Order());
        Assert.Equal(_players.Order(), last.Select(p => p.UserId).Order());
        Assert.All(last, play => Assert.Equal((_charts[^1], YearStarts.AddDays(-160)), (play.ChartId, play.OccurredAt)));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public async Task OnePlayersReadsGiveWhatEverybodysGiveForThem()
    {
        await SeedPlays();
        foreach (var chart in _charts)
            await new EFPhoenixRecordsRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()),
                Mock.Of<IChartRepository>(), Mock.Of<IXXChartAttemptRepository>(), Mock.Of<IMediator>(),
                Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory)).UpdateBestAttempt(
                MixEnum.Phoenix, _players[4], new RecordedPhoenixScore(chart, 900_000, null, false, YearStarts));
        var mixes = new[] { MixEnum.Phoenix, MixEnum.Phoenix2 };
        var plays = await All(Reader().GetPlays(mixes, YearStarts, YearEnds));
        var passes = await All(Reader().GetPassesBefore(MixEnum.Phoenix, YearStarts));
        var last = await Reader().GetLastDatedPlaysBefore(MixEnum.Phoenix, YearStarts);

        foreach (var player in _players)
        {
            Assert.Equal(plays.Where(p => p.UserId == player).OrderBy(p => p.OccurredAt),
                (await All(Reader().GetPlays(mixes, YearStarts, YearEnds, player))).OrderBy(p => p.OccurredAt));
            Assert.Equal(passes.Where(p => p.UserId == player).OrderBy(p => p.ChartId),
                (await All(Reader().GetPassesBefore(MixEnum.Phoenix, YearStarts, player))).OrderBy(p => p.ChartId));
            Assert.Equal(last.Where(p => p.UserId == player),
                await Reader().GetLastDatedPlaysBefore(MixEnum.Phoenix, YearStarts, player));
        }

        Assert.Equal((await All(Reader().GetRecords())).OrderBy(r => r.ChartId),
            (await All(Reader().GetRecords(_players[4]))).OrderBy(r => r.ChartId));
        Assert.Empty(await All(Reader().GetRecords(_players[0])));
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task OnePlayersRowsAreFoundInAnIndexAndFetchedAFewHundredAtATimeByTheirIds()
    {
        var kept = (await SeedPlays()).Count(p => p.UserId == _players[4]);
        Assert.InRange(kept, EFStoredScoreReader.RowsOfAPlayerAtOnce + 1, 2 * EFStoredScoreReader.RowsOfAPlayerAtOnce);
        var watch = new ReadWatch();

        await All(Reader(watch).GetPlays(new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, YearStarts, YearEnds, _players[4]));

        Assert.Equal(3, watch.Reads.Count);
        Assert.Matches(@"^SELECT \[s\]\.\[Id\]\s+FROM", watch.Reads[0].Sql);
        Assert.All(watch.Reads.Skip(1), read => Assert.Matches(@"\[Id\] IN \(", read.Sql));
        Assert.All(watch.Reads.Skip(1), read => Assert.InRange(System.Text.RegularExpressions.Regex.Matches(read.Sql, "@few").Count,
            1, EFStoredScoreReader.RowsOfAPlayerAtOnce));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "DECK-005")]
    public async Task TheLastDatedPlaysComeWithTheReadOfThePlaysSinceThen(bool ofOnePlayer)
    {
        await SeedPlays();
        Guid? player = ofOnePlayer ? _players[4] : null;
        var watch = new ReadWatch();
        var reader = Reader(watch);
        await All(reader.GetPlays(new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, YearStarts, YearEnds, player));
        watch.Reads.Clear();

        var last = await reader.GetLastDatedPlaysBefore(MixEnum.Phoenix, YearStarts, player);

        Assert.Empty(watch.Reads);
        Assert.Equal((await Reader().GetLastDatedPlaysBefore(MixEnum.Phoenix, YearStarts, player)).OrderBy(p => p.UserId),
            last.OrderBy(p => p.UserId));
        Assert.Equal(ofOnePlayer ? 1 : _players.Length, last.Count);
        Assert.Empty(await reader.GetLastDatedPlaysBefore(MixEnum.Phoenix2, YearStarts, player));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    [Trait("Verifies", "DECK-005")]
    public async Task RecordsPastTheFirstPieceAreReadTooAndASeasonsAreNot()
    {
        const int seasons = 40;
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.Database.SetCommandTimeout(300);
        var kept = await database.Database.ExecuteSqlRawAsync(@"
            INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, SeasonId, RecordedDate, Score, IsBroken)
            SELECT NEWID(), u.Id, c.Id, m.Id, s.value, '2026-10-03T12:00:00+00:00', 900000 + s.value, 0
            FROM scores.[User] u CROSS JOIN scores.Chart c CROSS JOIN scores.Mix m CROSS JOIN GENERATE_SERIES(0, 39) s");
        Assert.True(kept > EFStoredScoreReader.RecordsAtOnce, $"{kept} records are one piece");

        var records = await All(Reader().GetRecords());

        Assert.Equal(kept / seasons, records.Length);
        Assert.Equal(records.Length, records.Select(r => (r.UserId, r.ChartId, r.Mix)).Distinct().Count());
        Assert.All(records, record => Assert.Equal(900_000, record.Score));
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task PlaysAreKeptUnderIdsThatFillThePiecesAlike()
    {
        await new EFScoreJournalRepository(_fixture.DbContextFactory).AppendObservations(Enumerable.Range(0, 1000)
            .Select(i => new ScoreJournalEntry(YearStarts.AddMinutes(4 * i), ScoreJournalEntry.OfficialImportSource,
                _players[0], _charts[0], 900_000, PhoenixPlate.FairGame, false)).ToArray(), CancellationToken.None);

        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var journal = database.Set<ScoreEventJournalEntity>();
        var pieces = new List<int>();
        for (var slice = 0; slice < IdSlices.Count; slice++) pieces.Add(await journal.Slice(e => e.Id, slice).CountAsync());

        Assert.Equal(1000, pieces.Sum());
        Assert.InRange(pieces.Max(), 8, 40);
    }
}
