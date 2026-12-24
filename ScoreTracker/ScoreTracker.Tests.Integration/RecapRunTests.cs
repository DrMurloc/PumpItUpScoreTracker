using System.Text.Json;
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
}
