using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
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
    private readonly TheSite _site;
    private Guid _player;
    private Guid _s20;
    private Guid _s21;

    public FindChartsTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        _site = new TheSite(fixture) { Now = Today };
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
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Theory]
    [InlineData(MixEnum.Phoenix, "PhoenixRecord")]
    [InlineData(MixEnum.XX, "BestAttempt")]
    [Trait("Verifies", "PQL-001")]
    [Trait("Verifies", "PQL-015")]
    public async Task AFilterCostsNoStatementButThePlayersBestsAndTheirListsOnce(MixEnum mix, string bests)
    {
        Assert.NotEmpty(await _site.Statements(async () => Assert.Equal(new[] { _s20, _s21 }.Order(), (await Find("", mix: mix)).Order())));

        Assert.Empty(await _site.Statements(async () =>
            Assert.Equal([_s20], await Find("level = S20 and song notlike 'x%' and passDifficulty = none", mix: mix))));

        const string aboutThePlayer = "passed = false and savedIn = none and countsIn = none";
        var ofThePlayer = await _site.Statements(async () => Assert.Equal(2, (await Find(aboutThePlayer, _player, mix)).Length));
        Assert.Equal(2, ofThePlayer.Count);
        Assert.Single(ofThePlayer, sql => sql.Contains($"[scores].[{bests}]"));
        Assert.Single(ofThePlayer, sql => sql.Contains("[scores].[SavedChart]"));

        Assert.Empty(await _site.Statements(async () =>
        {
            foreach (var field in new[]
                         { "passed = false", "played = false", "grade = none", "score = none", "recordedDays = none" })
                Assert.Equal(2, (await Find($"{aboutThePlayer} and {field}", _player, mix)).Length);
        }));
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    [Trait("Verifies", "PQL-017")]
    public async Task ALetterOfAFilterCostsNoStatementOnceThePlayerIsKnown()
    {
        Task<PqlHelp> Help(string text) => _site.Send(new GetPqlHelpQuery(MixEnum.Phoenix, _player, text, text.Length) { Search = "" });

        var first = await _site.Statements(async () => Assert.Equal(2, (await Help("")).Count));
        Assert.Single(first, sql => sql.Contains("[scores].[SavedChart]"));

        Assert.Empty(await _site.Statements(async () =>
        {
            foreach (var text in new[] { "p", "passed = ", "passed = false and savedIn = ", "countsIn = none and s20" })
                Assert.NotNull((await Help(text)).List);
        }));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-013")]
    public async Task ALetterTypedOnTheChartListCostsNoStatementAndOneSortedByPopularityCountsItsPageAlone()
    {
        Task<ChartListPage> Ask(string? text, string? filter = null, ChartSearchSort? sort = null) =>
            _site.Send(new GetChartListQuery(MixEnum.Phoenix, _player) { Text = text, Filter = filter, Sort = sort });
        Assert.NotEmpty(await _site.Statements(() => Ask("s")));

        Assert.Empty(await _site.Statements(async () =>
        {
            Assert.Equal(2, (await Ask(null)).Count);
            Assert.Equal(0, (await Ask("nobody made this")).Count);
            Assert.Equal(_s20, Assert.Single((await Ask("s20", "passed = false", ChartSearchSort.MyGrade)).Charts).Chart.Id);
        }));

        Assert.NotEmpty(await _site.Statements(() => Ask(null, sort: ChartSearchSort.Popularity)));
        Assert.Contains("[scores].[PhoenixRecord]",
            Assert.Single(await _site.Statements(() => Ask("s20", sort: ChartSearchSort.Popularity))));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    public async Task OverTheMixesEachMixsNumberAndEveryStopOfAThumbCostNoStatementOnceTheListWasAsked()
    {
        var everyMix = Enum.GetValues<MixEnum>();
        await _site.Send(new GetChartListQuery(MixEnum.Phoenix, _player));
        Assert.Empty(await _site.Statements(() => _site.Send(new GetChartListQuery(MixEnum.Phoenix, _player) { Filter = "passed = false" })));
        Assert.NotEmpty(await _site.Statements(() => _site.Send(new GetChartListQuery(everyMix, _player) { Text = "s20" })));

        Assert.Empty(await _site.Statements(async () =>
        {
            var numbers = await _site.Send(new GetMixNumbersQuery(everyMix, _player) { Text = "s20", Filter = "passedOn = none" });
            Assert.Equal([(MixEnum.XX, 1), (MixEnum.Phoenix, 1)], numbers.Charts.Select(mix => (mix.Key, mix.Value)).OrderBy(mix => mix.Key));
            Assert.Empty(numbers.Passed!);
            foreach (var mix in everyMix)
                await _site.Send(new GetChartListQuery(mix, _player) { Text = "s20", Filter = "passedOn = none", FilterIsFrom = everyMix });
        }));
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-015")]
    public async Task WhatAPlayerDoesShowsWithTheirNextFilter()
    {
        var lists = _site.Get<IChartListRepository>();
        Assert.Equal(2, (await Find("passed = false and savedIn = none and countsIn = none", _player)).Length);

        await lists.SaveChart(_player, ChartListType.ToDo, _s20, CancellationToken.None);
        Assert.Equal([_s20], await Find("savedIn = 'To Do'", _player));

        await lists.RemoveChart(_player, ChartListType.ToDo, _s20, CancellationToken.None);
        Assert.Empty(await Find("savedIn = 'To Do'", _player));

        await _site.Get<IPhoenixRecordRepository>().UpdateBestAttempt(MixEnum.Phoenix, _player,
            new RecordedPhoenixScore(_s21, PhoenixScore.From(990_000), PhoenixPlate.SuperbGame, false, Today));
        Assert.Equal([_s21], await Find("passed = true and plate = 'SG' and recordedDays = 0", _player));
        Assert.Equal([_s21], await Find("countsIn = 'PUMBILITY'", _player));
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-015")]
    public async Task ABestOnAnOldMixShowsAndGoesWithTheNextFilter()
    {
        var attempts = _site.Get<IXXChartAttemptRepository>();
        var charts = (await _site.Get<IChartRepository>().GetCharts(MixEnum.XX)).ToArray();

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
        await _site.Get<IAccountPurgeRepository>().DeleteAllForUser(_player);
        Assert.Empty(await Find("played = true", _player, MixEnum.XX));
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    [Trait("Verifies", "PQL-027")]
    [Trait("Verifies", "PQL-029")]
    public async Task OverEveryMixTheFactsAreReadOnceAndAPlayersOldBestsInOneRead()
    {
        var everyMix = Enum.GetValues<MixEnum>();
        var onXx = (await _site.Get<IChartRepository>().GetCharts(MixEnum.XX)).Single(chart => chart.Id == _s20);
        Task SetBest(XXLetterGrade grade) => _site.Get<IXXChartAttemptRepository>()
            .SetBestAttempt(_player, onXx, new XXChartAttempt(grade, false, null, Today), Today);
        await SetBest(XXLetterGrade.A);
        Assert.Equal(new[] { _s20, _s21 }.Order(), (await Find("", null, everyMix)).Order());
        Assert.Empty(await _site.Statements(async () =>
        {
            Assert.Equal([_s20], await Find("level = S20 and onMix = 'XX'", null, everyMix));
            Assert.Equal(2, (await Find("debut = false or debut = true", null, MixEnum.XX, MixEnum.Prex3)).Length);
        }));

        var first = await _site.Statements(async () =>
            Assert.Equal([_s20], await Find("passedOn = 'XX' and passed = false", _player, everyMix)));
        Assert.Single(first, sql => sql.Contains("[scores].[BestAttempt]"));
        Assert.Equal(everyMix.Count(mix => !mix.UsesLegacyScoring()), first.Count(sql => sql.Contains("[scores].[PhoenixRecord]")));
        Assert.Empty(await _site.Statements(async () => Assert.Equal([_s21], await Find("passedOn = none", _player, everyMix))));

        await SetBest(XXLetterGrade.SSS);
        var again = await _site.Statements(async () =>
            Assert.Equal([_s20], await Find("grade = 'SSS'", _player, MixEnum.XX, MixEnum.Prex3)));
        Assert.Contains("[scores].[BestAttempt]", Assert.Single(again));
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ACatalogThatChangesShowsWithTheNextFilter()
    {
        var charts = _site.Get<IChartRepository>();
        Assert.Equal(2, (await Find("noteCount = none and channel = none")).Length);

        await charts.UpdateNoteCount(MixEnum.Phoenix, _s20, 1234);
        Assert.Equal([_s20], await Find("noteCount = 1234"));

        var songId = await charts.CreateSong("Brand New", "Brand New", new Uri("https://example.invalid/new.png"),
            SongType.Arcade, TimeSpan.FromMinutes(2), "Someone", Bpm.From(180));
        await _site.Send(new SetSongChannelCommand(MixEnum.Phoenix, songId, Channel.KPop));
        var version = await _site.Send(new CreateMixVersionCommand(MixEnum.Phoenix, "2.13.0", null));
        var added = await charts.CreateChart(MixEnum.Phoenix, songId, ChartType.Double, 22, "Channel",
            new Uri("https://example.invalid/video"), "Stepper", version);
        charts.ClearCache();
        Assert.Equal([added], await Find("version = '2.13.0' and channel = 'K-Pop' and song = brand new"));

        await _site.Send(new SetSongChannelCommand(MixEnum.Phoenix, songId, Channel.Xross));
        Assert.Equal([added], await Find("channel = 'Xross'"));

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.ChartMix.Where(chart => chart.ChartId == _s21)
                .ExecuteUpdateAsync(chart => chart.SetProperty(c => c.Level, 23));
        }

        charts.ClearCache();
        Assert.Equal([_s21], await Find("level = S23"));
    }

    private Task<Guid[]> Find(string filter, Guid? userId = null, MixEnum mix = MixEnum.Phoenix)
    {
        return Find(filter, userId, [mix]);
    }

    private async Task<Guid[]> Find(string filter, Guid? userId, params MixEnum[] mixes)
    {
        var found = await _site.Send(new FindChartsQuery(mixes, filter, userId));
        Assert.Null(found.Mistake);
        return found.Charts!.Select(chart => chart.Id).ToArray();
    }
}
