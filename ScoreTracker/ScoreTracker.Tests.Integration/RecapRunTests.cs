using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.Recaps.Infrastructure.Entities;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class RecapRunTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));

    private readonly Mock<IBus> _bus = new();
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private ServiceProvider _site;
    private DateTimeOffset _now = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);

    public RecapRunTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        _site = AfterAStart();
    }

    private ServiceProvider AfterAStart()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()));
        services.AddInfrastructure(new AzureBlobConfiguration(),
            new SqlConfiguration { ConnectionString = _fixture.ConnectionString }, new SendGridConfiguration());
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => _now);
        services.AddSingleton(clock.Object);
        services.AddSingleton(_bus.Object);
        services.AddSingleton(Mock.Of<IMessageScheduler>());
        services.AddTransient<RecapSaga>();
        services.AddTransient<AccountPurgeConsumer>();
        return services.BuildServiceProvider();
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private Task Run()
    {
        return _site.GetRequiredService<RecapSaga>().Consume(Mock.Of<ConsumeContext<RebuildRecapsCommand>>(c =>
            c.Message == new RebuildRecapsCommand()));
    }

    private async Task WorkOutAlone(Guid userId, int hoursLater)
    {
        _now = _now.AddHours(hoursLater);
        var context = new Mock<ConsumeContext<RecapSaga.WorkOutOnceQuietCommand>>();
        context.SetupGet(c => c.Message).Returns(new RecapSaga.WorkOutOnceQuietCommand(userId));
        await _site.GetRequiredService<RecapSaga>().Consume(context.Object);
        context.Verify(c => c.Publish(It.IsAny<RebuildRecapsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private async Task Score(Guid userId, Guid chartId, MixEnum mix, int score = 950_000, Guid? sessionId = null)
    {
        await _site.GetRequiredService<IScoreJournalRepository>().AppendObservations(new[]
        {
            new ScoreJournalEntry(Played, ScoreJournalEntry.OfficialImportSource, userId, chartId, score,
                PhoenixPlate.FairGame, false, mix, sessionId, new JudgementCounts(900, 40, 5, 2, 3))
        }, CancellationToken.None);
        await _site.GetRequiredService<IPhoenixRecordRepository>().UpdateBestAttempt(mix, userId,
            new RecordedPhoenixScore(chartId, score, PhoenixPlate.FairGame, false, Played));
    }

    private async Task Delete(Guid userId, MixEnum mix)
    {
        await _site.GetRequiredService<IScoreJournalRepository>().DeleteForUser(userId, mix, CancellationToken.None);
        await _site.GetRequiredService<IPhoenixRecordRepository>().DeleteAllForUser(userId, mix);
    }

    private async Task<IReadOnlyDictionary<Guid, (string Mix, int Plays, int Passed, int? Ahead)[]>> Recaps()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapEntity>().AsNoTracking().ToArrayAsync()).ToDictionary(r => r.UserId, r =>
            JsonDocument.Parse(r.Deck).RootElement.GetProperty("facts").EnumerateArray().Select(f =>
                (f.GetProperty("mix").GetString()!, f.GetProperty("plays").GetInt32(),
                    f.GetProperty("chartsPassed").GetInt32(),
                    f.TryGetProperty("aheadOf", out var ahead) ? ahead.GetProperty("people").GetInt32() : (int?)null))
                .ToArray());
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    [Trait("Verifies", "DECK-009")]
    public async Task ADeletionBeforeTheYearIsClosedShowsInTheNextRunAndTakesTheRecapWhenNothingIsLeft()
    {
        var playerOne = await _seed.SeedUserAsync();
        var playerTwo = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await Score(playerOne, chart, MixEnum.Phoenix2);
        await Score(playerOne, chart, MixEnum.Phoenix);
        await Score(playerTwo, chart, MixEnum.Phoenix2, 960_000);

        await Run();
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null), ("Phoenix", 1, 1, null) }, (await Recaps())[playerOne]);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)1) }, (await Recaps())[playerTwo]);

        await Delete(playerOne, MixEnum.Phoenix2);
        await Run();
        Assert.Equal(new[] { ("Phoenix", 1, 1, (int?)null) }, (await Recaps())[playerOne]);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, (await Recaps())[playerTwo]);

        await Delete(playerOne, MixEnum.Phoenix);
        await Run();
        Assert.Equal(playerTwo, Assert.Single(await Recaps()).Key);
    }

    private async Task<DateTimeOffset?> WorkedOutAt(Guid userId)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapEntity>().AsNoTracking().SingleOrDefaultAsync(r => r.UserId == userId))?.WorkedOutAt;
    }

    private void VerifyToldThatScoresChanged(Guid userId, int times)
    {
        _bus.Verify(b => b.Publish(new StoredScoresChangedEvent(userId, MixEnum.Phoenix2), It.IsAny<CancellationToken>()),
            Times.Exactly(times));
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-021")]
    public async Task AnImportItsUndoAndTwoDeletionsEachShowInTheirPlayersRecapAloneRightAfterwards()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        var another = await _seed.SeedPhoenixChartAsync(22);
        await _seed.AddToMixAsync(another, TestDataSeeder.Phoenix2MixId, 22);
        await Run();
        var morning = await WorkedOutAt(playerTwo);
        var mediator = _site.GetRequiredService<IMediator>();

        var import = await mediator.Send(new BeginScoreSessionCommand(playerOne, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource));
        await Score(playerOne, another, MixEnum.Phoenix2, sessionId: import);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 2, 2, (int?)null) }, (await Recaps())[playerOne]);

        await mediator.Send(new UndoScoreSessionCommand(playerOne, import));
        VerifyToldThatScoresChanged(playerOne, 1);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, (await Recaps())[playerOne]);

        await mediator.Send(new WipeUserScoresCommand(playerOne, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.PlayHistory));
        VerifyToldThatScoresChanged(playerOne, 2);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 0, 1, (int?)null) }, (await Recaps())[playerOne]);

        await mediator.Send(new WipeUserScoresCommand(playerOne, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.BestScores));
        VerifyToldThatScoresChanged(playerOne, 3);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal((null, morning), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    private async Task<byte[]?> Morning()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<RecapMorningEntity>().Select(edition => edition.Morning).SingleAsync();
    }

    private static bool Names(byte[] morning, Guid player)
    {
        using var read = new MemoryStream();
        using (var packed = new BrotliStream(new MemoryStream(morning[32..]), CompressionMode.Decompress)) packed.CopyTo(read);
        return read.ToArray().AsSpan().IndexOf(player.ToByteArray()) >= 0;
    }

    private async Task<(Guid PlayerOne, Guid PlayerTwo, Guid Chart)> TwoPlayersOnOneChart()
    {
        var (playerOne, playerTwo) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await Score(playerOne, chart, MixEnum.Phoenix2);
        await Score(playerTwo, chart, MixEnum.Phoenix2, 960_000);
        foreach (var player in new[] { playerOne, playerTwo })
            await _site.GetRequiredService<IPlayerHistoryRepository>().WriteHistory(MixEnum.Phoenix2,
                new PlayerRatingRecord(player, Played, 17, 17, 17, 0, 1), CancellationToken.None);
        return (playerOne, playerTwo, chart);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AfterAStartAnImportIsComparedWithTheMorningOnRecordAndWithoutARun()
    {
        var (playerOne, playerTwo, chart) = await TwoPlayersOnOneChart();
        await Run();
        var morning = await WorkedOutAt(playerTwo);

        await _site.DisposeAsync();
        _site = AfterAStart();
        await Score(playerOne, chart, MixEnum.Phoenix2, 970_000);
        await WorkOutAlone(playerOne, 1);

        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)1) }, (await Recaps())[playerOne]);
        Assert.Equal((_now, morning), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task AMorningIsSavedInPiecesThatAddUpAlsoOverALongerOne()
    {
        await TwoPlayersOnOneChart();
        await Run();
        var inOnePiece = (await Morning())!;
        var morning = (await _site.GetRequiredService<IRecapRepository>().GetMorning("2026", CancellationToken.None))!;

        var watch = new SqlWatch();
        await new EFRecapRepository(watch.On(_fixture)) { BytesOfAMorningAtOnce = 500 }.SaveMorning(morning, CancellationToken.None);

        Assert.Equal(inOnePiece, await Morning());
        Assert.Equal(1 + (inOnePiece.Length + 499) / 500, watch.Changes.Count);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgedAccountIsOutOfTheMorningOnRecordWithTheNextRun()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        await Run();
        Assert.True(Names((await Morning())!, playerOne) && Names((await Morning())!, playerTwo));

        await _site.GetRequiredService<AccountPurgeConsumer>().Consume(Mock.Of<ConsumeContext<AccountPurgeStartedEvent>>(c =>
            c.Message == new AccountPurgeStartedEvent(playerOne)));
        await Run();

        Assert.Equal((false, true), (Names((await Morning())!, playerOne), Names((await Morning())!, playerTwo)));
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task OnceTheRecapIsFinalNoMorningIsKept()
    {
        await TwoPlayersOnOneChart();
        await Run();
        Assert.NotNull(await Morning());

        _now = new DateTimeOffset(2027, 2, 2, 11, 45, 0, TimeSpan.Zero);
        await Run();

        Assert.Null(await Morning());
        Assert.Equal(2, (await Recaps()).Count);
    }

    private async Task<JsonNode> SummaryOf(Guid userId, Action<JsonNode>? changed = null)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = await database.Set<RecapEntity>().SingleAsync(r => r.UserId == userId);
        var summary = JsonNode.Parse(row.Summary)!;
        if (changed == null) return summary;

        changed(summary);
        row.Summary = summary.ToJsonString();
        await database.SaveChangesAsync();
        return summary;
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    [Trait("Verifies", "Y26TYPE-008")]
    public async Task ARunKeepsTheTypeTheOneBeforeSavedAndARunWithOtherRulesDoesNot()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await _site.GetRequiredService<IScoreJournalRepository>().AppendObservations(Enumerable.Range(0, 50).Select(i =>
            new ScoreJournalEntry(Played.AddMinutes(4 * i), ScoreJournalEntry.OfficialImportSource, player, chart, 950_000 + i,
                PhoenixPlate.FairGame, false, MixEnum.Phoenix2, Judgements: new JudgementCounts(900, 40, 5, 2, 3))).ToArray(),
            CancellationToken.None);

        await Run();
        var chosen = (await SummaryOf(player))["type"]!.GetValue<string>();
        Assert.Equal(("Specialist", "WhatsTheOtherPadFor"), (chosen, (await SummaryOf(player))["behindTheType"]!.GetValue<string>()));

        await SummaryOf(player, summary => summary["type"] = "Collector");
        await Run();
        Assert.Equal("Collector", (await SummaryOf(player))["type"]!.GetValue<string>());

        await SummaryOf(player, summary => summary["rules"] = 0);
        await Run();
        Assert.Equal(chosen, (await SummaryOf(player))["type"]!.GetValue<string>());
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-014")]
    public async Task SomebodyWasFirstSeenOnTheirFirstRatingOnAnyMix()
    {
        var (playerOne, playerTwo) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var history = _site.GetRequiredService<IPlayerHistoryRepository>();
        foreach (var (player, mix, day) in new[] { (playerOne, MixEnum.Phoenix2, 9), (playerOne, MixEnum.Phoenix, 4), (playerOne, MixEnum.Rise, 6), (playerTwo, MixEnum.Phoenix, 7) })
            await history.WriteHistory(mix, new PlayerRatingRecord(player, Played.AddDays(day), 17, 17, 17, 0, 12), CancellationToken.None);

        Assert.Equal(new Dictionary<Guid, DateTimeOffset> { [playerOne] = Played.AddDays(4), [playerTwo] = Played.AddDays(7) },
            await history.GetFirstSeen(null, CancellationToken.None));
        Assert.Equal(Played.AddDays(7), Assert.Single(await history.GetFirstSeen(playerTwo, CancellationToken.None)).Value);
        Assert.Empty(await history.GetFirstSeen(Guid.NewGuid(), CancellationToken.None));
    }
}
