using System.Text.Json;
using System.Text.Json.Nodes;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Contracts.Queries;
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
public sealed class RecapFillTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private TheSite _site;

    public RecapFillTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        _site = new TheSite(fixture) { Now = new DateTimeOffset(2026, 12, 14, 11, 45, 0, TimeSpan.Zero) };
    }

    private async Task UntilOneMinuteAfterTheOther(Func<Task<bool>> isSo)
    {
        for (var i = 0; i < 600 && !await isSo(); i++)
        {
            _site.Now = _site.Now.AddMinutes(1);
            await Task.Delay(100);
        }

        Assert.True(await isSo());
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private async Task Fill()
    {
        for (var goesOn = true; goesOn;)
        {
            goesOn = false;
            var step = new Mock<ConsumeContext<BringRecapsUpToDateCommand>>();
            step.SetupGet(c => c.Message).Returns(new BringRecapsUpToDateCommand());
            step.Setup(c => c.Publish(It.IsAny<BringRecapsUpToDateCommand>(), It.IsAny<CancellationToken>()))
                .Callback(() => goesOn = true).Returns(Task.CompletedTask);
            await _site.Get<RecapSaga>().Consume(step.Object);
        }
    }

    private async Task Restart()
    {
        await _site.DisposeAsync();
        _site = new TheSite(_fixture) { Now = _site.Now };
    }

    private async Task Open(Guid userId, int hoursLater)
    {
        _site.Now = _site.Now.AddHours(hoursLater);
        await _site.Get<RecapSaga>().Consume(Mock.Of<ConsumeContext<RecapSaga.WorkOutWhoWasOpenedCommand>>(c =>
            c.Message == new RecapSaga.WorkOutWhoWasOpenedCommand(userId)));
    }

    private async Task WorkOutAlone(Guid userId, int hoursLater)
    {
        _site.Now = _site.Now.AddHours(hoursLater);
        var context = new Mock<ConsumeContext<RecapSaga.WorkOutOnceQuietCommand>>();
        context.SetupGet(c => c.Message).Returns(new RecapSaga.WorkOutOnceQuietCommand(userId));
        await _site.Get<RecapSaga>().Consume(context.Object);
    }

    private async Task Score(Guid userId, Guid chartId, MixEnum mix, int score = 950_000, Guid? sessionId = null)
    {
        await _site.Get<IScoreJournalRepository>().AppendObservations(new[]
        {
            new ScoreJournalEntry(Played, ScoreJournalEntry.OfficialImportSource, userId, chartId, score,
                PhoenixPlate.FairGame, false, mix, sessionId, new JudgementCounts(900, 40, 5, 2, 3))
        }, CancellationToken.None);
        await _site.Get<IPhoenixRecordRepository>().UpdateBestAttempt(mix, userId,
            new RecordedPhoenixScore(chartId, score, PhoenixPlate.FairGame, false, Played));
    }

    private async Task Delete(Guid userId, MixEnum mix)
    {
        await _site.Get<IScoreJournalRepository>().DeleteForUser(userId, mix, CancellationToken.None);
        await _site.Get<IPhoenixRecordRepository>().DeleteAllForUser(userId, mix);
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
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-028")]
    [Trait("Verifies", "DECK-029")]
    public async Task WhatSomebodyDeletesIsComparedWithNobodyAndTakesTheirRecapWhenNothingIsLeft()
    {
        var playerOne = await _seed.SeedUserAsync();
        var playerTwo = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await Score(playerOne, chart, MixEnum.Phoenix2);
        await Score(playerOne, chart, MixEnum.Phoenix);
        await Score(playerTwo, chart, MixEnum.Phoenix2, 960_000);

        await Fill();
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null), ("Phoenix", 1, 1, null) }, (await Recaps())[playerOne]);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)1) }, (await Recaps())[playerTwo]);

        await Delete(playerOne, MixEnum.Phoenix2);
        await WorkOutAlone(playerOne, 1);
        await Open(playerTwo, 30);
        Assert.Equal(new[] { ("Phoenix", 1, 1, (int?)null) }, (await Recaps())[playerOne]);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, (await Recaps())[playerTwo]);

        await Delete(playerOne, MixEnum.Phoenix);
        await Restart();
        await Fill();
        Assert.Equal(playerTwo, Assert.Single(await Recaps()).Key);
    }

    private async Task<DateTimeOffset?> WorkedOutAt(Guid userId)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapEntity>().AsNoTracking().SingleOrDefaultAsync(r => r.UserId == userId))?.WorkedOutAt;
    }

    private void VerifyToldThatScoresChanged(Guid userId, int times)
    {
        _site.Bus.Verify(b => b.Publish(new StoredScoresChangedEvent(userId, MixEnum.Phoenix2), It.IsAny<CancellationToken>()),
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
        await Fill();
        var ofTheFill = await WorkedOutAt(playerTwo);

        var import = await _site.Send(new BeginScoreSessionCommand(playerOne, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource));
        await Score(playerOne, another, MixEnum.Phoenix2, sessionId: import);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 2, 2, (int?)null) }, (await Recaps())[playerOne]);

        await _site.Send(new UndoScoreSessionCommand(playerOne, import));
        VerifyToldThatScoresChanged(playerOne, 1);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, (await Recaps())[playerOne]);

        await _site.Send(new WipeUserScoresCommand(playerOne, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.PlayHistory));
        VerifyToldThatScoresChanged(playerOne, 2);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal(new[] { ("Phoenix2", 0, 1, (int?)null) }, (await Recaps())[playerOne]);

        await _site.Send(new WipeUserScoresCommand(playerOne, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.BestScores));
        VerifyToldThatScoresChanged(playerOne, 3);
        await WorkOutAlone(playerOne, 1);
        Assert.Equal((null, ofTheFill), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    private async Task<(Guid PlayerOne, Guid PlayerTwo, Guid Chart)> TwoPlayersOnOneChart()
    {
        var (playerOne, playerTwo) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await Score(playerOne, chart, MixEnum.Phoenix2);
        await Score(playerTwo, chart, MixEnum.Phoenix2, 960_000);
        foreach (var player in new[] { playerOne, playerTwo })
            await _site.Get<IPlayerHistoryRepository>().WriteHistory(MixEnum.Phoenix2,
                new PlayerRatingRecord(player, Played, 17, 17, 17, 0, 1), CancellationToken.None);
        return (playerOne, playerTwo, chart);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "DECK-028")]
    public async Task AfterAStartAnImportIsComparedWithWhatWasSavedOfTheOthers()
    {
        var (playerOne, playerTwo, chart) = await TwoPlayersOnOneChart();
        await Fill();
        var ofTheFill = await WorkedOutAt(playerTwo);

        await Restart();
        await Score(playerOne, chart, MixEnum.Phoenix2, 970_000);
        await WorkOutAlone(playerOne, 1);

        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)1) }, (await Recaps())[playerOne]);
        Assert.Equal((_site.Now, ofTheFill), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task AnImportTheSiteForgotIsWorkedOutAfterTheNextStartAndNobodyElseIs()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        var another = await _seed.SeedPhoenixChartAsync(22);
        await _seed.AddToMixAsync(another, TestDataSeeder.Phoenix2MixId, 22);
        await Fill();
        var ofTheFill = await WorkedOutAt(playerTwo);

        _site.Now = _site.Now.AddHours(1);
        var import = await _site.Send(new BeginScoreSessionCommand(playerOne, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource));
        await Score(playerOne, another, MixEnum.Phoenix2, sessionId: import);
        await Restart();
        _site.Now = _site.Now.AddMinutes(5);
        await Fill();

        Assert.Equal(new[] { ("Phoenix2", 2, 2, (int?)null) }, (await Recaps())[playerOne]);
        Assert.Equal((_site.Now, ofTheFill), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    private async Task TheSiteStopsRightAfterItWasTold<T>() where T : class
    {
        var told = _site.Bus.Invocations.Select(call => call.Arguments[0]).OfType<T>().Single();
        await Assert.IsAssignableFrom<IConsumer<T>>(_site.Get<ScoresChangedConsumer>())
            .Consume(Mock.Of<ConsumeContext<T>>(c => c.Message == told));
        await Restart();
        _site.Now = _site.Now.AddMinutes(5);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-027")]
    public async Task AnUndoAndADeletionTheSiteForgotAreWorkedOutAfterTheNextStartAndNobodyElseIs()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        var another = await _seed.SeedPhoenixChartAsync(22);
        await _seed.AddToMixAsync(another, TestDataSeeder.Phoenix2MixId, 22);
        var import = await _site.Send(new BeginScoreSessionCommand(playerOne, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource));
        await Score(playerOne, another, MixEnum.Phoenix2, sessionId: import);
        await Fill();
        var ofTheFill = await WorkedOutAt(playerTwo);
        Assert.Equal(new[] { ("Phoenix2", 2, 2, (int?)null) }, (await Recaps())[playerOne]);

        await _site.Send(new UndoScoreSessionCommand(playerOne, import));
        await TheSiteStopsRightAfterItWasTold<ScoreSessionUndoneEvent>();
        await Fill();
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, (await Recaps())[playerOne]);

        await _site.Send(new WipeUserScoresCommand(playerOne, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.PlayHistory));
        await TheSiteStopsRightAfterItWasTold<PlayerScoreDataDeletedEvent>();
        await Fill();
        Assert.Equal(new[] { ("Phoenix2", 0, 1, (int?)null) }, (await Recaps())[playerOne]);
        Assert.Equal((_site.Now, ofTheFill), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-029")]
    public async Task OneMessageOnTheBusFillsEverybodysRecapAndAnImportAndAnOpeningEachBringTheirPlayersUpToDate()
    {
        var (imports, isOpened, chart) = await TwoPlayersOnOneChart();
        for (var i = 0; i < 10; i++) await Score(await _seed.SeedUserAsync(), chart, MixEnum.Phoenix2, 900_000 + i);
        await _site.DisposeAsync();
        _site = await TheSite.WithItsBus(_fixture);
        var bus = _site.Get<IBus>();

        await bus.Publish(new BringRecapsUpToDateCommand());
        await UntilOneMinuteAfterTheOther(async () => await HowManyAreCompared() == 12);
        var ofTheFill = await WhenEverybodyWasWorkedOut();
        Assert.Equal(12, ofTheFill.Count);

        await Score(imports, chart, MixEnum.Phoenix2, 970_000);
        await bus.Publish(new StoredScoresChangedEvent(imports, MixEnum.Phoenix2));
        await UntilOneMinuteAfterTheOther(async () => await WorkedOutAt(imports) > ofTheFill[imports]);

        _site.Now = _site.Now.AddDays(2);
        _site.Player = new User(isOpened, "PLAYERTWO", true, null, new Uri("https://example.invalid/avatar.png"), null);
        await _site.Send(new GetRecapQuery("2026", isOpened));
        await UntilOneMinuteAfterTheOther(async () => await WorkedOutAt(isOpened) > ofTheFill[isOpened]);
        await _site.DisposeAsync();

        Assert.Equal((11, 10), ((await Recaps())[imports].Single().Ahead, (await Recaps())[isOpened].Single().Ahead));
        Assert.Equal(new[] { imports, isOpened }.Order(), (await WhenEverybodyWasWorkedOut())
            .Where(player => player.Value != ofTheFill[player.Key]).Select(player => player.Key).Order());
    }

    private async Task<int> HowManyAreCompared()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<RecapPartEntity>().CountAsync(part => part.IsCompared);
    }

    private async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> WhenEverybodyWasWorkedOut()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<RecapEntity>().ToDictionaryAsync(recap => recap.UserId, recap => recap.WorkedOutAt);
    }

    private async Task<Guid[]> WhoHasAPart()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapPartEntity>().Select(part => part.UserId).ToArrayAsync()).Order().ToArray();
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgedAccountTakesWhatWasKeptOfItAlong()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        await Fill();

        await _site.Get<AccountPurgeConsumer>().Consume(Mock.Of<ConsumeContext<AccountPurgeStartedEvent>>(c =>
            c.Message == new AccountPurgeStartedEvent(playerOne)));
        await Open(playerOne, 30);
        await Open(playerTwo, 0);

        Assert.Equal(playerTwo, Assert.Single(await WhoHasAPart()));
        Assert.Equal(new[] { ("Phoenix2", 1, 1, (int?)null) }, Assert.Single(await Recaps()).Value);
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task OnceTheRecapIsFinalEverybodyIsWorkedOutOneLastTimeAndNothingIsKeptToCompareWith()
    {
        var (playerOne, playerTwo, _) = await TwoPlayersOnOneChart();
        await Fill();
        Assert.Equal(new[] { playerOne, playerTwo }.Order(), await WhoHasAPart());

        var theEnd = _site.Now = new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero);
        await Fill();
        _site.Now = _site.Now.AddDays(3);
        await Restart();
        await Fill();

        Assert.Empty(await WhoHasAPart());
        Assert.Equal((theEnd, theEnd), (await WorkedOutAt(playerOne), await WorkedOutAt(playerTwo)));
    }

    private async Task ARelease()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Set<RecapPartEntity>().ExecuteUpdateAsync(p => p.SetProperty(row => row.MadeBy, 1));
        await Restart();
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
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "Y26TYPE-008")]
    public async Task ANewSlideKeepsTheTypeTheyHaveAndNewRulesDoNot()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        await _site.Get<IScoreJournalRepository>().AppendObservations(Enumerable.Range(0, 50).Select(i =>
            new ScoreJournalEntry(Played.AddMinutes(4 * i), ScoreJournalEntry.OfficialImportSource, player, chart, 950_000 + i,
                PhoenixPlate.FairGame, false, MixEnum.Phoenix2, Judgements: new JudgementCounts(900, 40, 5, 2, 3))).ToArray(),
            CancellationToken.None);

        await Fill();
        var chosen = (await SummaryOf(player))["type"]!.GetValue<string>();
        Assert.Equal(("Specialist", "WhatsTheOtherPadFor"), (chosen, (await SummaryOf(player))["behindTheType"]!.GetValue<string>()));

        await SummaryOf(player, summary => summary["type"] = "Collector");
        await ARelease();
        await Fill();
        Assert.Equal("Collector", (await SummaryOf(player))["type"]!.GetValue<string>());

        await SummaryOf(player, summary => summary["rules"] = 0);
        await ARelease();
        await Fill();
        Assert.Equal(chosen, (await SummaryOf(player))["type"]!.GetValue<string>());
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-014")]
    public async Task SomebodyWasFirstSeenOnTheirFirstRatingOnAnyMix()
    {
        var (playerOne, playerTwo) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var history = _site.Get<IPlayerHistoryRepository>();
        foreach (var (player, mix, day) in new[] { (playerOne, MixEnum.Phoenix2, 9), (playerOne, MixEnum.Phoenix, 4), (playerOne, MixEnum.Rise, 6), (playerTwo, MixEnum.Phoenix, 7) })
            await history.WriteHistory(mix, new PlayerRatingRecord(player, Played.AddDays(day), 17, 17, 17, 0, 12), CancellationToken.None);

        Assert.Equal(new Dictionary<Guid, DateTimeOffset> { [playerOne] = Played.AddDays(4), [playerTwo] = Played.AddDays(7) },
            await history.GetFirstSeen(CancellationToken.None));
    }
}
