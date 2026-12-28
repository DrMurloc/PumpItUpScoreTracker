using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class FindChartsTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Today = new(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly ReadWatch _watch = new();
    private Guid _player;
    private Guid _s20;
    private Guid _s21;
    private ServiceProvider _services = null!;

    public FindChartsTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _player = await _seed.SeedUserAsync();
        _s20 = await _seed.SeedPhoenixChartAsync(20);
        _s21 = await _seed.SeedPhoenixChartAsync(21);
        await _seed.SeedGhostChartAsync(20);
        await _seed.AddToMixAsync(_s20, MixIds.For(MixEnum.XX), 20);
        await _seed.AddToMixAsync(_s21, MixIds.For(MixEnum.XX), 21);
        _services = new ServiceCollection().AddLogging().AddMemoryCache()
            .AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()))
            .AddInfrastructure(new AzureBlobConfiguration(),
                new SqlConfiguration { ConnectionString = _fixture.ConnectionString }, new SendGridConfiguration())
            .AddTransient<IScoreProjector, ScoreProjector>()
            .AddSingleton<IDateTimeOffsetAccessor>(new FixedClock(Today))
            .AddSingleton(Mock.Of<ICurrentUserAccessor>())
            .AddSingleton(Mock.Of<IRandomNumberGenerator>())
            .AddSingleton(Mock.Of<IBus>())
            .AddSingleton<IDbContextFactory<ChartAttemptDbContext>>(_watch.On(_fixture))
            .BuildServiceProvider();
    }

    public async Task DisposeAsync() => await _services.DisposeAsync();

    [Theory]
    [InlineData(MixEnum.Phoenix, "PhoenixRecord")]
    [InlineData(MixEnum.XX, "BestAttempt")]
    [Trait("Verifies", "PQL-001")]
    [Trait("Verifies", "PQL-015")]
    public async Task AFilterCostsNoStatementButThePlayersBestsAndTheirListsOnce(MixEnum mix, string bests)
    {
        Assert.Equal(new[] { _s20, _s21 }.Order(), (await Find("", mix: mix)).Order());
        Assert.NotEmpty(_watch.Reads);

        _watch.Reads.Clear();
        Assert.Equal([_s20], await Find("level = S20 and song notlike 'x%' and passDifficulty = none", mix: mix));
        Assert.Empty(_watch.Reads);

        const string aboutThePlayer = "passed = false and savedIn = none and countsIn = none";
        Assert.Equal(2, (await Find(aboutThePlayer, _player, mix)).Length);
        Assert.Single(_watch.Of(bests));
        Assert.Single(_watch.Of("SavedChart"));
        Assert.Equal(2, _watch.Reads.Count);

        _watch.Reads.Clear();
        foreach (var field in new[]
                     { "passed = false", "played = false", "grade = none", "score = none", "recordedDays = none" })
            Assert.Equal(2, (await Find($"{aboutThePlayer} and {field}", _player, mix)).Length);
        Assert.Empty(_watch.Reads);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    [Trait("Verifies", "PQL-017")]
    public async Task ALetterOfAFilterCostsNoStatementOnceThePlayerIsKnown()
    {
        async Task<PqlHelp> Help(string text) => await _services.GetRequiredService<IMediator>()
            .Send(new GetPqlHelpQuery(MixEnum.Phoenix, _player, text, text.Length) { Search = "" });

        Assert.Equal(2, (await Help("")).Count);
        Assert.Single(_watch.Of("SavedChart"));

        _watch.Reads.Clear();
        foreach (var text in new[] { "p", "passed = ", "passed = false and savedIn = ", "countsIn = none and s20" })
            Assert.NotNull((await Help(text)).List);
        Assert.Empty(_watch.Reads);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-015")]
    public async Task WhatAPlayerDoesShowsWithTheirNextFilter()
    {
        var lists = _services.GetRequiredService<IChartListRepository>();
        Assert.Equal(2, (await Find("passed = false and savedIn = none and countsIn = none", _player)).Length);

        await lists.SaveChart(_player, ChartListType.ToDo, _s20, CancellationToken.None);
        Assert.Equal([_s20], await Find("savedIn = 'To Do'", _player));

        await lists.RemoveChart(_player, ChartListType.ToDo, _s20, CancellationToken.None);
        Assert.Empty(await Find("savedIn = 'To Do'", _player));

        await _services.GetRequiredService<IPhoenixRecordRepository>().UpdateBestAttempt(MixEnum.Phoenix, _player,
            new RecordedPhoenixScore(_s21, PhoenixScore.From(990_000), PhoenixPlate.SuperbGame, false, Today));
        Assert.Equal([_s21], await Find("passed = true and plate = 'SG' and recordedDays = 0", _player));
        Assert.Equal([_s21], await Find("countsIn = 'PUMBILITY'", _player));
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-015")]
    public async Task ABestOnAnOldMixShowsAndGoesWithTheNextFilter()
    {
        var attempts = _services.GetRequiredService<IXXChartAttemptRepository>();
        var charts = (await _services.GetRequiredService<IChartRepository>().GetCharts(MixEnum.XX)).ToArray();

        async Task Record()
        {
            foreach (var chart in charts)
                await attempts.SetBestAttempt(_player, chart, new XXChartAttempt(XXLetterGrade.SS, false, null, Today),
                    Today);
        }

        Assert.Empty(await Find("passed = true", _player, MixEnum.XX));
        await Record();
        Assert.Equal(2, (await Find("grade = 'SS' and recordedDays = 0", _player, MixEnum.XX)).Length);

        await attempts.SetBestAttempt(_player, charts.Single(chart => chart.Id == _s20),
            new XXChartAttempt(XXLetterGrade.SSS, false, null, Today), Today);
        Assert.Equal([_s20], await Find("grade = 'SSS'", _player, MixEnum.XX));

        await attempts.RemoveBestAttempt(_player, charts.Single(chart => chart.Id == _s20));
        Assert.Equal([_s21], await Find("passed = true", _player, MixEnum.XX));

        await attempts.DeleteAllForUser(_player, MixEnum.XX);
        Assert.Empty(await Find("played = true", _player, MixEnum.XX));

        await Record();
        Assert.Equal(2, (await Find("played = true", _player, MixEnum.XX)).Length);
        await _services.GetRequiredService<IAccountPurgeRepository>().DeleteAllForUser(_player);
        Assert.Empty(await Find("played = true", _player, MixEnum.XX));
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ACatalogThatChangesShowsWithTheNextFilter()
    {
        var charts = _services.GetRequiredService<IChartRepository>();
        Assert.Equal(2, (await Find("noteCount = none and channel = none")).Length);

        await charts.UpdateNoteCount(MixEnum.Phoenix, _s20, 1234);
        Assert.Equal([_s20], await Find("noteCount = 1234"));

        var songId = await charts.CreateSong("Brand New", "Brand New", new Uri("https://example.invalid/new.png"),
            SongType.Arcade, TimeSpan.FromMinutes(2), "Someone", Bpm.From(180));
        await _services.GetRequiredService<IMediator>()
            .Send(new SetSongChannelCommand(MixEnum.Phoenix, songId, Channel.KPop));
        var version = await _services.GetRequiredService<IMediator>()
            .Send(new CreateMixVersionCommand(MixEnum.Phoenix, "2.13.0", null));
        var added = await charts.CreateChart(MixEnum.Phoenix, songId, ChartType.Double, 22, "Channel",
            new Uri("https://example.invalid/video"), "Stepper", version);
        charts.ClearCache();
        Assert.Equal([added], await Find("version = '2.13.0' and channel = 'K-Pop' and song = brand new"));

        await _services.GetRequiredService<IMediator>()
            .Send(new SetSongChannelCommand(MixEnum.Phoenix, songId, Channel.Xross));
        Assert.Equal([added], await Find("channel = 'Xross'"));

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.ChartMix.Where(chart => chart.ChartId == _s21)
                .ExecuteUpdateAsync(chart => chart.SetProperty(c => c.Level, 23));
        }

        charts.ClearCache();
        Assert.Equal([_s21], await Find("level = S23"));
    }

    private async Task<Guid[]> Find(string filter, Guid? userId = null, MixEnum mix = MixEnum.Phoenix)
    {
        var found = await _services.GetRequiredService<IMediator>().Send(new FindChartsQuery(mix, filter, userId));
        Assert.Null(found.Mistake);
        return found.Charts!.Select(chart => chart.Id).ToArray();
    }
}
