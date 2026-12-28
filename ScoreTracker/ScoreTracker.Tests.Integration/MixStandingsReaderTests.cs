using System.Data.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using ScoreTracker.WeeklyChallenge.Infrastructure;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class MixStandingsReaderTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private EFChartRepository _charts = null!;
    private CountedFactory _database = null!;
    private MixStandingsReader _reader = null!;

    public MixStandingsReaderTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _database = new CountedFactory(_fixture.ConnectionString);
        _charts = new EFChartRepository(NewCache(), _database);
        _reader = new MixStandingsReader(Ratings(), Scores(), new EFPlayerNumberRepository(_database),
            new EFLeaderboardMondayRepository(_database), new EFChallengeEntryReader(_database), _charts,
            new EFUserRepository(_database, NewCache()), NewCache(), new FixedClock(DateTimeOffset.UtcNow));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static MemoryCache NewCache() => new(new MemoryCacheOptions());

    private EFPlayerStatsRepository Ratings() => new(_database, NewCache());

    private EFPhoenixRecordsRepository Scores() => new(_database, NewCache(), Mock.Of<IChartRepository>(),
        new EFXXChartAttemptRepository(_database, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(),
        new PeerScoreStore(_database));

    private Task GivenRatings(MixEnum mix, Guid userId, double pumbility, int passes = 20, double coOps = 0,
        SeasonId season = default)
    {
        return Ratings().SaveStats(mix, userId, new PlayerStatsRecord(userId, (int)(pumbility + coOps), 20, passes, coOps, 0,
            pumbility, 980_000, 20, pumbility, 0, 20, 0, 0, 1, 20.5, 20.25, 1), season, CancellationToken.None);
    }

    private async Task GivenAttempts(MixEnum mix, Guid userId, params (string Grade, int? Score, bool IsBroken)[] attempts)
    {
        await _seed.EnsureMixAsync(MixIds.For(mix));
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var attempt in attempts)
            database.Add(new BestAttemptEntity
            {
                Id = Guid.NewGuid(), UserId = userId, ChartId = await _seed.SeedChartAsync(), MixId = MixIds.For(mix),
                LetterGrade = attempt.Grade, Score = attempt.Score, IsBroken = attempt.IsBroken
            });
        await database.SaveChangesAsync();
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    [Trait("Verifies", "BOARDS-004")]
    public async Task AMixIsEveryoneWithARowOnItPrivateOrNotFromTheirAllTimeRow()
    {
        var open = await _seed.SeedUserAsync("PlayerOne");
        var hidden = await _seed.SeedUserAsync("PlayerTwo", isPublic: false);
        var elsewhere = await _seed.SeedUserAsync("PlayerThree");
        await GivenRatings(MixEnum.Phoenix2, open, 17_828.4, passes: 412, coOps: 1_043);
        await GivenRatings(MixEnum.Phoenix2, open, 99, season: SeasonId.From(2026, 4));
        await GivenRatings(MixEnum.Phoenix2, hidden, 16_000.5);
        await GivenRatings(MixEnum.Phoenix, elsewhere, 15_000);
        await new EFPlayerNumberRepository(_database).Save(MixEnum.Phoenix2, open,
            new[] { new PlayerNumber(PlayerNumberKind.CoOpPasses, 12), new PlayerNumber(PlayerNumberKind.Plays, 900) },
            CancellationToken.None);
        await new EFPlayerNumberRepository(_database).Save(MixEnum.Phoenix, open,
            new[] { new PlayerNumber(PlayerNumberKind.CoOpPasses, 40) }, CancellationToken.None);

        var players = (await _reader.Read(MixEnum.Phoenix2, CancellationToken.None)).Players.ToDictionary(p => p.User.Id);

        Assert.Equal(new[] { open, hidden }.Order(), players.Keys.Order());
        Assert.False(players[hidden].User.IsPublic);
        var figures = players[open].Figures;
        Assert.Equal((17_828.4, 17_828, 412, 400), (figures.Pumbility, figures.Completion, figures.ChartsPassed,
            figures.SinglesAndDoublesPassed!.Value));
        Assert.Null(players[hidden].Figures.SinglesAndDoublesPassed);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task APlayerWithSumsAndNoRatingsIsReadToo()
    {
        var rated = await _seed.SeedUserAsync("PlayerOne");
        var typedOnly = await _seed.SeedUserAsync("PlayerTwo");
        await GivenRatings(MixEnum.Phoenix2, rated, 17_828.4);
        await new EFPlayerNumberRepository(_database).Save(MixEnum.Phoenix2, typedOnly,
            new[]
            {
                new PlayerNumber(PlayerNumberKind.WeeklyCharts, 1_334.70, 3), new PlayerNumber(PlayerNumberKind.BestWeek, 700.25),
                new PlayerNumber(PlayerNumberKind.DailyStep, 690, 2)
            }, CancellationToken.None);
        await new EFLeaderboardMondayRepository(_database).Replace(MixEnum.Phoenix2, new DateOnly(2026, 12, 21),
            new[] { new MondayFigure(typedOnly, LeaderboardKind.WeeklyCharts, 990.5) }, CancellationToken.None);

        var players = (await _reader.Read(MixEnum.Phoenix2, CancellationToken.None)).Players.ToDictionary(p => p.User.Id);

        var figures = players[typedOnly].Figures;
        Assert.Equal((1_334.70, 3, 700.25), (figures.WeeklyCharts, figures.WeeksCounted, figures.BestWeek));
        Assert.Equal((690, 2, 345), (figures.DailyStep, figures.DaysCounted, figures.DailyStepAverage));
        Assert.Equal(0, figures.Pumbility);
        Assert.Equal(990.5, players[typedOnly].OnMonday[LeaderboardKind.WeeklyCharts]);
        Assert.Empty(players[rated].OnMonday);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-014")]
    public async Task HardmodeComesFromTheAllTimeRowAndCoOpIsAShareOfTheMixsOrdinaryCoOps()
    {
        var player = await _seed.SeedUserAsync("PlayerOne");
        await GivenRatings(MixEnum.Phoenix2, player, 17_828.4, coOps: 60.8);
        await GivenRatings(MixEnum.Phoenix2, player, 99, season: SeasonId.From(2026, 4));
        await new EFHardmodeRatingRepository(_database, NullLogger<EFHardmodeRatingRepository>.Instance).Save(
            MixEnum.Phoenix2, new[] { new HardmodeRatingRow(player, 9_100.5, 6_200.25, 5_300.125, 50, 31, 28) },
            CancellationToken.None);
        await _seed.AddToMixAsync(await _seed.SeedPhoenixChartAsync(2, "CoOp"), TestDataSeeder.Phoenix2MixId, 2);
        await _seed.AddToMixAsync(await _seed.SeedPhoenixChartAsync(3, "CoOp"), TestDataSeeder.Phoenix2MixId, 3, isGhost: true);
        await _seed.AddToMixAsync(await _seed.SeedPhoenixChartAsync(20), TestDataSeeder.Phoenix2MixId, 20);

        var figures = Assert.Single((await _reader.Read(MixEnum.Phoenix2, CancellationToken.None)).Players).Figures;

        Assert.Equal((9_100.5, 6_200.25, 5_300.125),
            (figures.Hardmode, figures.SinglesHardmode, figures.DoublesHardmode));
        Assert.Equal((50, 31, 28), (figures.HardmodeHeld, figures.SinglesHardmodeHeld, figures.DoublesHardmodeHeld));
        Assert.Equal(50, figures.CoOpCompletion, 9);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-005")]
    public async Task AnOlderMixAddsUpEveryScoreAndTalliesThePasses()
    {
        var player = await _seed.SeedUserAsync("PlayerOne");
        var gradesOnly = await _seed.SeedUserAsync("PlayerTwo");
        await GivenAttempts(MixEnum.XX, player, ("SSS", 2_000_000_000, false), ("SSS", 1_500_000_000, true), ("A", null, false));
        await GivenAttempts(MixEnum.XX, gradesOnly, ("SS", null, false), ("S", null, false));
        await GivenAttempts(MixEnum.Prime2, player, ("SSS", 5, false));

        var totals = (await _reader.Read(MixEnum.XX, CancellationToken.None)).Players
            .ToDictionary(p => p.User.Id, p => p.Figures.Legacy!);

        Assert.Equal(new LegacyScoreTotals(player, 3_500_000_000, 2, 3, 2, 1, 0, 0, 1), totals[player]);
        Assert.Equal(new LegacyScoreTotals(gradesOnly, 0, 0, 2, 2, 0, 1, 1, 0), totals[gradesOnly]);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, 5)]
    [InlineData(MixEnum.Phoenix2, 5)]
    [InlineData(MixEnum.Rise, 5)]
    [InlineData(MixEnum.XX, 2)]
    [Trait("Verifies", "BOARDS-011")]
    public async Task TheFirstLookAtAMixCostsAFewStatementsAndTheNextWithinAMinuteNone(MixEnum mix, int statements)
    {
        var players = new List<Guid>();
        for (var i = 0; i < 3; i++) players.Add(await _seed.SeedUserAsync());
        foreach (var player in players)
            if (mix.HasPumbility()) await GivenRatings(mix, player, 1_000);
            else await GivenAttempts(mix, player, ("A", 900_000, false));
        await _charts.GetCharts(mix);
        _database.Statements = 0;

        var first = await _reader.Read(mix, CancellationToken.None);

        Assert.Equal(3, first.Players.Count);
        Assert.Equal(statements, _database.Statements);

        Assert.Same(first, await _reader.Read(mix, CancellationToken.None));
        Assert.Equal(statements, _database.Statements);
    }

    private sealed class CountedFactory(string connectionString) : DbCommandInterceptor,
        IDbContextFactory<ChartAttemptDbContext>
    {
        public int Statements { get; set; }

        public ChartAttemptDbContext CreateDbContext()
        {
            return new ChartAttemptDbContext(new DbContextOptionsBuilder<ChartAttemptDbContext>()
                .UseSqlServer(connectionString).AddInterceptors(this).Options, VerticalModelContributions.All());
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Statements++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
