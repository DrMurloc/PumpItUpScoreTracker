using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Infrastructure.Entities;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class RecapReadsTests : IAsyncLifetime
{
    private const int TheUsualLimit = 30;

    private static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly ReadWatch _watch = new();
    private readonly ServiceProvider _site;

    public RecapReadsTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()));
        services.AddInfrastructure(new AzureBlobConfiguration(),
            new SqlConfiguration { ConnectionString = fixture.ConnectionString }, new SendGridConfiguration());
        services.ConfigureDbContext<ChartAttemptDbContext>(o => o.AddInterceptors(_watch));
        services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(d =>
            d.Now == new DateTimeOffset(2026, 12, 14, 11, 45, 0, TimeSpan.Zero)));
        services.AddSingleton(Mock.Of<IBus>());
        services.AddSingleton(Mock.Of<IMessageScheduler>());
        services.AddTransient<RecapSaga>();
        _site = services.BuildServiceProvider();
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private async Task GivenANewcomerWithARecordAndAPlaceOnABoard()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        var play = new ScoreJournalEntry(Played, ScoreJournalEntry.OfficialImportSource, player, chart, 950_000,
            PhoenixPlate.FairGame, false, MixEnum.Phoenix2, Judgements: new JudgementCounts(900, 40, 5, 2, 3));
        await _site.GetRequiredService<IScoreJournalRepository>().AppendObservations(new[]
        {
            play, play with { Mix = MixEnum.Phoenix }, play with { Mix = MixEnum.Phoenix, OccurredAt = Played.AddYears(-1) }
        }, CancellationToken.None);
        await _site.GetRequiredService<IPhoenixRecordRepository>().UpdateBestAttempt(MixEnum.Phoenix2, player,
            new RecordedPhoenixScore(chart, 950_000, PhoenixPlate.FairGame, false, Played));

        await _site.GetRequiredService<IPlayerHistoryRepository>().WriteHistory(MixEnum.Phoenix2,
            new PlayerRatingRecord(player, Played, 17, 17, 17, 0, 12), CancellationToken.None);

        var boards = new EFOfficialSnapshotRepository(_fixture.DbContextFactory,
            new MemoryCache(new MemoryCacheOptions()));
        var tag = (await boards.EnsurePlayers(MixEnum.Phoenix2, new[] { ("OURS#1", (Uri?)null) }, Played,
            CancellationToken.None)).Single();
        await new EFOfficialPlayerIdentityRepository(_fixture.DbContextFactory).LinkPlayer(MixEnum.Phoenix2, "OURS#1",
            player, Played, CancellationToken.None);
        var board = await boards.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "a board", chart, "Single", 20,
            CancellationToken.None);
        var week = await boards.CreateRun(MixEnum.Phoenix2, false, Played, CancellationToken.None);
        await boards.WritePlacements(week, new[] { new PlacementRow(board.Id, tag.Id, 1, 950_000) },
            CancellationToken.None);
        await boards.Seal(week, Played.AddMinutes(41), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-028")]
    public async Task ApartFromTheOneQuestionWhoIsBehindEveryReadOfABigTableNamesItsPlayersAndKeepsToTheUsualTime()
    {
        await GivenANewcomerWithARecordAndAPlaceOnABoard();
        _watch.Reads.Clear();

        await _site.GetRequiredService<RecapSaga>().Consume(Mock.Of<ConsumeContext<BringRecapsUpToDateCommand>>(c =>
            c.Message == new BringRecapsUpToDateCommand()));

        var whoIsBehind = Assert.Single(_watch.Of("ScoreSession"), sql => sql.Contains("[scores].[User]"));
        foreach (var table in new[] { "ScoreEventJournal", "PhoenixRecord", "OfficialLeaderboardPlacement" })
        {
            var reads = _watch.Of(table).Where(sql => sql != whoIsBehind).ToArray();
            Assert.NotEmpty(reads);
            Assert.All(reads, sql => Assert.Matches(@"\[(UserId|Id)\] (=|IN) (@|\(@)", sql));
        }

        Assert.All(_watch.Reads, read => Assert.Equal(TheUsualLimit, read.Limit));
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal((1, 1), (await database.Set<RecapEntity>().CountAsync(), await database.Set<RecapPartEntity>().CountAsync()));
    }
}
