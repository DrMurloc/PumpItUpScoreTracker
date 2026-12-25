using System.Text.Json;
using System.Text.Json.Nodes;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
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
public sealed class RecapRunTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly ServiceProvider _site;

    public RecapRunTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()));
        services.AddInfrastructure(new AzureBlobConfiguration(),
            new SqlConfiguration { ConnectionString = fixture.ConnectionString }, new SendGridConfiguration());
        services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(d =>
            d.Now == new DateTimeOffset(2026, 12, 14, 11, 45, 0, TimeSpan.Zero)));
        services.AddSingleton(Mock.Of<IBus>());
        services.AddTransient<RecapSaga>();
        _site = services.BuildServiceProvider();
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private Task Run()
    {
        return _site.GetRequiredService<RecapSaga>().Consume(Mock.Of<ConsumeContext<RebuildRecapsCommand>>(c =>
            c.Message == new RebuildRecapsCommand()));
    }

    private async Task Score(Guid userId, Guid chartId, MixEnum mix, int score = 950_000)
    {
        await _site.GetRequiredService<IScoreJournalRepository>().AppendObservations(new[]
        {
            new ScoreJournalEntry(Played, ScoreJournalEntry.OfficialImportSource, userId, chartId, score,
                PhoenixPlate.FairGame, false, mix, Judgements: new JudgementCounts(900, 40, 5, 2, 3))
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
