using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;
using ScoreTracker.WeeklyChallenge.Infrastructure;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFWeeklyTourneyRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Expiration = new(2026, 5, 23, 0, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public EFWeeklyTourneyRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFWeeklyTourneyRepository BuildRepository() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task RegisterWeeklyChartAndGetWeeklyChartsRoundTrip()
    {
        var chartA = Guid.NewGuid();
        var chartB = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.RegisterWeeklyChart(MixEnum.Phoenix, new WeeklyTournamentChart(chartA, Expiration), CancellationToken.None);
        await writer.RegisterWeeklyChart(MixEnum.Phoenix, new WeeklyTournamentChart(chartB, Expiration), CancellationToken.None);

        var charts = (await BuildRepository().GetWeeklyCharts(MixEnum.Phoenix, CancellationToken.None)).ToList();

        Assert.Equal(2, charts.Count);
        Assert.Contains(charts, c => c.ChartId == chartA);
        Assert.Contains(charts, c => c.ChartId == chartB);
    }

    [Fact]
    public async Task SaveEntryAndGetEntriesRoundTripPreservesAllFields()
    {
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var entry = new WeeklyTournamentEntry(userId, chartId,
            Score: PhoenixScore.From(950000), Plate: PhoenixPlate.SuperbGame,
            IsBroken: false, PhotoUrl: new Uri("https://example.invalid/photo.png"),
            CompetitiveLevel: 18.5);

        await BuildRepository().SaveEntry(MixEnum.Phoenix, entry, ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);

        var entries = (await BuildRepository().GetEntries(MixEnum.Phoenix, chartId: null, CancellationToken.None)).ToList();

        Assert.Single(entries);
        Assert.Equal(userId, entries[0].UserId);
        Assert.Equal(chartId, entries[0].ChartId);
        Assert.Equal(950000, (int)entries[0].Score);
        Assert.Equal(PhoenixPlate.SuperbGame, entries[0].Plate);
        Assert.False(entries[0].IsBroken);
        Assert.Equal(new Uri("https://example.invalid/photo.png"), entries[0].PhotoUrl);
        Assert.Equal(18.5, entries[0].CompetitiveLevel);
    }

    [Fact]
    public async Task SaveEntryRoundTripsTheTrustSource()
    {
        var manual = new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 900000,
            PhoenixPlate.MarvelousGame, false, null, 17.0);
        var official = new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 950000,
            PhoenixPlate.SuperbGame, false, null, 18.0);
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, manual, ChallengeEntrySource.Manual, wasWithinRange: true, CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, official, ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);

        var withSources = (await BuildRepository().GetEntriesWithSources(MixEnum.Phoenix, null,
            CancellationToken.None)).ToList();

        Assert.Equal(ChallengeEntrySource.Manual,
            withSources.Single(e => e.Entry.UserId == manual.UserId).Source);
        Assert.Equal(ChallengeEntrySource.Official,
            withSources.Single(e => e.Entry.UserId == official.UserId).Source);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    public async Task SaveEntryRoundTripsAToolsPostedPlayOnRise()
    {
        var posted = new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 905000, null, false, null, 18.2);
        await BuildRepository().SaveEntry(MixEnum.Rise, posted, ChallengeEntrySource.Tool, wasWithinRange: true,
            CancellationToken.None);

        var stored = (await BuildRepository().GetEntriesWithSources(MixEnum.Rise, null, CancellationToken.None))
            .Single(e => e.Entry.UserId == posted.UserId);

        Assert.Equal(ChallengeEntrySource.Tool, stored.Source);
        Assert.Null(stored.Entry.Plate);
        Assert.False(stored.Entry.IsBroken);
        Assert.Equal(905000, (int)stored.Entry.Score);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-026")]
    public async Task SaveEntryRoundTripsWhenTheScoreCameInAndTheScoreBefore()
    {
        var tuesday = new DateTimeOffset(2026, 11, 24, 18, 0, 0, TimeSpan.Zero);
        var thursday = new DateTimeOffset(2026, 11, 26, 20, 30, 0, TimeSpan.Zero);
        var first = new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 963846, PhoenixPlate.FairGame, false,
            null, 20.0, tuesday);
        await BuildRepository().SaveEntry(MixEnum.Phoenix2, first, ChallengeEntrySource.Manual, wasWithinRange: true,
            CancellationToken.None);
        var stored = Assert.Single(await BuildRepository().GetEntriesWithSources(MixEnum.Phoenix2, first.ChartId,
            CancellationToken.None));

        Assert.Equal(first, stored.Entry);

        var better = first with { Score = 971200, ScoreSetAt = thursday, ScoreBefore = 963846 };
        await BuildRepository().SaveEntry(MixEnum.Phoenix2, better, ChallengeEntrySource.Official,
            wasWithinRange: true, CancellationToken.None);
        stored = Assert.Single(await BuildRepository().GetEntriesWithSources(MixEnum.Phoenix2, first.ChartId,
            CancellationToken.None));

        Assert.Equal(better, stored.Entry);
        Assert.Equal(ChallengeEntrySource.Official, stored.Source);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-026")]
    public async Task AnEntryTheOldSiteWroteReadsAsOneWithNoTimeKnown()
    {
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        await using (var context = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[WeeklyUserEntry] ([UserId], [ChartId], [MixId], [Score], [Plate], [IsBroken], [WasWithinRange], [CompetitiveLevel], [Photo], [Source]) VALUES ({userId}, {chartId}, {MixIds.For(MixEnum.Phoenix2)}, {948210}, {"FairGame"}, {false}, {true}, {19.4}, NULL, {(int)ChallengeEntrySource.Official})");
        }

        var stored = Assert.Single(await BuildRepository().GetEntriesWithSources(MixEnum.Phoenix2, null,
            CancellationToken.None));

        Assert.Equal(new WeeklyTournamentEntry(userId, chartId, 948210, PhoenixPlate.FairGame, false, null, 19.4),
            stored.Entry);
        Assert.Null(stored.Entry.ScoreSetAt);
        Assert.Null(stored.Entry.ScoreBefore);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task SaveEntryUpdatesExistingForSameUserAndChart()
    {
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartId, 900000,
            PhoenixPlate.MarvelousGame, false, null, 17.0), ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartId, 970000,
            PhoenixPlate.SuperbGame, false, null, 18.0), ChallengeEntrySource.Manual, wasWithinRange: true, CancellationToken.None);

        var entries = (await BuildRepository().GetEntries(MixEnum.Phoenix, chartId, CancellationToken.None)).ToList();

        Assert.Single(entries);
        Assert.Equal(970000, (int)entries[0].Score);
        Assert.Equal(PhoenixPlate.SuperbGame, entries[0].Plate);
        Assert.Equal(18.0, entries[0].CompetitiveLevel);
    }

    [Fact]
    public async Task GetEntriesFiltersByChartId()
    {
        var userId = Guid.NewGuid();
        var chartA = Guid.NewGuid();
        var chartB = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartA, 900000,
            PhoenixPlate.MarvelousGame, false, null, 17.0), ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartB, 950000,
            PhoenixPlate.SuperbGame, false, null, 18.0), ChallengeEntrySource.Manual, wasWithinRange: true, CancellationToken.None);

        var onChartA = (await BuildRepository().GetEntries(MixEnum.Phoenix, chartA, CancellationToken.None)).ToList();

        Assert.Single(onChartA);
        Assert.Equal(chartA, onChartA[0].ChartId);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    [Trait("Verifies", "WEEKLY-026")]
    public async Task ClearTheBoardRemovesBothWeeklyChartsAndUserEntries()
    {
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.RegisterWeeklyChart(MixEnum.Phoenix, new WeeklyTournamentChart(chartId, Expiration), CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartId, 900000,
            PhoenixPlate.MarvelousGame, false, null, 17.0), ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);

        await writer.ClearTheBoard(MixEnum.Phoenix, CancellationToken.None);

        var charts = (await BuildRepository().GetWeeklyCharts(MixEnum.Phoenix, CancellationToken.None)).ToList();
        var entries = (await BuildRepository().GetEntries(MixEnum.Phoenix, null, CancellationToken.None)).ToList();

        Assert.Empty(charts);
        Assert.Empty(entries);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task WriteAlreadyPlayedChartsAddsOnlyChartsNotAlreadyTracked()
    {
        var existing = Guid.NewGuid();
        var newChart = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.WriteAlreadyPlayedCharts(MixEnum.Phoenix, new[] { existing }, CancellationToken.None);
        await writer.WriteAlreadyPlayedCharts(MixEnum.Phoenix, new[] { existing, newChart }, CancellationToken.None);

        var allCharts = (await BuildRepository().GetAlreadyPlayedCharts(MixEnum.Phoenix, CancellationToken.None)).ToList();

        Assert.Equal(2, allCharts.Count);
        Assert.Contains(existing, allCharts);
        Assert.Contains(newChart, allCharts);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-001")]
    public async Task RiseArcadeAndPhoenix2KeepOneChartsEntriesAndPoolApart()
    {
        var conflict = Guid.NewGuid();
        var playerOne = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.RegisterWeeklyChart(MixEnum.RiseArcade, new WeeklyTournamentChart(conflict, Expiration),
            CancellationToken.None);
        await writer.RegisterWeeklyChart(MixEnum.Phoenix2, new WeeklyTournamentChart(conflict, Expiration),
            CancellationToken.None);
        await writer.SaveEntry(MixEnum.RiseArcade, new WeeklyTournamentEntry(playerOne, conflict, 950000,
            PhoenixPlate.SuperbGame, false, null, 20.0), ChallengeEntrySource.Manual, wasWithinRange: true,
            CancellationToken.None);
        await writer.WriteAlreadyPlayedCharts(MixEnum.Phoenix2, new[] { conflict }, CancellationToken.None);

        var reader = BuildRepository();
        Assert.Single(await reader.GetEntries(MixEnum.RiseArcade, conflict, CancellationToken.None));
        Assert.Empty(await reader.GetEntries(MixEnum.Phoenix2, conflict, CancellationToken.None));
        Assert.Contains(conflict, await reader.GetAlreadyPlayedCharts(MixEnum.Phoenix2, CancellationToken.None));
        Assert.DoesNotContain(conflict,
            await reader.GetAlreadyPlayedCharts(MixEnum.RiseArcade, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-001")]
    public async Task BoardsAreIsolatedPerMix()
    {
        var userId = Guid.NewGuid();
        var phoenixChart = Guid.NewGuid();
        var phoenix2Chart = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.RegisterWeeklyChart(MixEnum.Phoenix, new WeeklyTournamentChart(phoenixChart, Expiration),
            CancellationToken.None);
        await writer.RegisterWeeklyChart(MixEnum.Phoenix2, new WeeklyTournamentChart(phoenix2Chart, Expiration),
            CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, phoenixChart, 900000,
            PhoenixPlate.MarvelousGame, false, null, 17.0), ChallengeEntrySource.Official, wasWithinRange: true, CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix2, new WeeklyTournamentEntry(userId, phoenix2Chart, 950000,
            PhoenixPlate.SuperbGame, false, null, 18.0), ChallengeEntrySource.Manual, wasWithinRange: true, CancellationToken.None);

        await writer.ClearTheBoard(MixEnum.Phoenix, CancellationToken.None);

        var reader = BuildRepository();
        Assert.Empty(await reader.GetWeeklyCharts(MixEnum.Phoenix, CancellationToken.None));
        Assert.Empty(await reader.GetEntries(MixEnum.Phoenix, null, CancellationToken.None));
        var phoenix2Charts = (await reader.GetWeeklyCharts(MixEnum.Phoenix2, CancellationToken.None)).ToList();
        var phoenix2Entries = (await reader.GetEntries(MixEnum.Phoenix2, null, CancellationToken.None)).ToList();
        Assert.Single(phoenix2Charts);
        Assert.Equal(phoenix2Chart, phoenix2Charts[0].ChartId);
        Assert.Single(phoenix2Entries);
        Assert.Equal(950000, (int)phoenix2Entries[0].Score);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task WriteHistoriesAndGetPastEntriesRoundTrip()
    {
        var date = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var history = new UserTourneyHistory(userId, chartId, ReceivedOn: date, Place: 1,
            CompetitiveLevel: 18.5, Score: PhoenixScore.From(970000),
            Plate: PhoenixPlate.SuperbGame, IsBroken: false, WasWithinRange: true,
            Source: ChallengeEntrySource.Official);

        await BuildRepository().WriteHistories(MixEnum.Phoenix, new[] { history }, CancellationToken.None);

        var pastEntries = (await BuildRepository().GetPastEntries(MixEnum.Phoenix, date, CancellationToken.None)).ToList();

        Assert.Single(pastEntries);
        Assert.Equal(userId, pastEntries[0].UserId);
        Assert.Equal(chartId, pastEntries[0].ChartId);
        Assert.Equal(970000, (int)pastEntries[0].Score);
        Assert.Equal(PhoenixPlate.SuperbGame, pastEntries[0].Plate);
        Assert.Equal(18.5, pastEntries[0].CompetitiveLevel);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task SeveralFinishedWeeksComeTogetherEachWithItsOwnEntriesOfTheMix()
    {
        var (first, second, other) = (new DateTimeOffset(2026, 11, 9, 5, 0, 2, 117, TimeSpan.Zero), new DateTimeOffset(2026, 11, 16, 5, 0, 7, TimeSpan.Zero), new DateTimeOffset(2026, 11, 2, 5, 0, 4, TimeSpan.Zero));
        var chart = Guid.NewGuid();
        UserTourneyHistory On(DateTimeOffset week, int score) => new(Guid.NewGuid(), chart, week, 1, 18.5, score, null, true, true, ChallengeEntrySource.Official);
        await BuildRepository().WriteHistories(MixEnum.Phoenix2, [On(first, 970_000), On(second, 960_000), On(second, 950_000), On(other, 940_000)], CancellationToken.None);
        await BuildRepository().WriteHistories(MixEnum.Phoenix, [On(second, 930_000)], CancellationToken.None);
        var dates = (await BuildRepository().GetPastDates(MixEnum.Phoenix2, CancellationToken.None)).Where(date => date != other).ToArray();

        var weeks = await BuildRepository().GetPastEntriesByWeek(MixEnum.Phoenix2, dates, CancellationToken.None);

        Assert.Equal(2, weeks.Count);
        Assert.Equal((970_000, true, 18.5), weeks[first].Select(entry => ((int)entry.Score, entry.IsBroken, entry.CompetitiveLevel)).Single());
        Assert.Equal([950_000, 960_000], weeks[second].Select(entry => (int)entry.Score).Order());
        Assert.Equal([950_000, 960_000, 970_000], (await BuildRepository().GetPastEntries(MixEnum.Phoenix2, dates, CancellationToken.None)).Select(entry => (int)entry.Score).Order());
        Assert.Empty(await BuildRepository().GetPastEntriesByWeek(MixEnum.Phoenix2, [], CancellationToken.None));
    }

    [Fact]
    public async Task SaveEntryStampsTheRangeVerdictAndResaveMovesIt()
    {
        var userId = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartId, 900000,
                PhoenixPlate.MarvelousGame, false, null, 17.0), ChallengeEntrySource.Manual,
            wasWithinRange: false, CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new WeeklyTournamentEntry(userId, chartId, 950000,
                PhoenixPlate.SuperbGame, false, null, 19.0), ChallengeEntrySource.Manual,
            wasWithinRange: true, CancellationToken.None);

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        var entity = context.Set<WeeklyUserEntry>().Single(e => e.UserId == userId && e.ChartId == chartId);
        Assert.True(entity.WasWithinRange);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task WriteHistoriesCarriesTheRangeVerdictIntoPlacings()
    {
        var date = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var inRange = new UserTourneyHistory(Guid.NewGuid(), Guid.NewGuid(), date, Place: 1,
            CompetitiveLevel: 20.0, Score: PhoenixScore.From(980000),
            Plate: PhoenixPlate.SuperbGame, IsBroken: false, WasWithinRange: true,
            Source: ChallengeEntrySource.Official);
        var sandbagged = new UserTourneyHistory(Guid.NewGuid(), Guid.NewGuid(), date, Place: 1,
            CompetitiveLevel: 25.0, Score: PhoenixScore.From(999000),
            Plate: PhoenixPlate.PerfectGame, IsBroken: false, WasWithinRange: false,
            Source: ChallengeEntrySource.Official);

        await BuildRepository().WriteHistories(MixEnum.Phoenix, new[] { inRange, sandbagged },
            CancellationToken.None);

        var placings = (await ((IWeeklyPlacingReader)BuildRepository()).GetAllPlacings(MixEnum.Phoenix,
            CancellationToken.None)).ToList();
        Assert.True(placings.Single(p => p.UserId == inRange.UserId).WasWithinRange);
        Assert.False(placings.Single(p => p.UserId == sandbagged.UserId).WasWithinRange);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-012")]
    [InlineData(ChallengeEntrySource.Official)]
    [InlineData(ChallengeEntrySource.Manual)]
    [InlineData(ChallengeEntrySource.Tool)]
    public async Task WriteHistoriesCarriesTheSourceIntoPlacings(ChallengeEntrySource source)
    {
        var history = new UserTourneyHistory(Guid.NewGuid(), Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 28, 5, 0, 0, TimeSpan.Zero), Place: 1, CompetitiveLevel: 20.0,
            Score: PhoenixScore.From(985000), Plate: PhoenixPlate.SuperbGame, IsBroken: false, WasWithinRange: true,
            Source: source);

        await BuildRepository().WriteHistories(MixEnum.Phoenix2, new[] { history }, CancellationToken.None);

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(source, context.Set<UserWeeklyPlacingEntity>().Single(p => p.UserId == history.UserId).Source);
    }
}
