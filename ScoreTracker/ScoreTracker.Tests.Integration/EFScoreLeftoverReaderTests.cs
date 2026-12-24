using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFScoreLeftoverReaderTests : IAsyncLifetime
{
    private const short ASeason = 20264;

    private static readonly DateTimeOffset Now = new(2026, 11, 10, 11, 30, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly EFScoreLeftoverReader _reader;
    private readonly TestDataSeeder _seed;

    public EFScoreLeftoverReaderTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _reader = new EFScoreLeftoverReader(fixture.DbContextFactory);
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public static TheoryData<string> TablesThePurgeEmpties =>
        new(EFAccountPurgeRepository.UserOwned.Select(type => type.Name));

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [MemberData(nameof(TablesThePurgeEmpties))]
    [Trait("Verifies", "PURGE-008")]
    public async Task ASingleRowInAnyTableThePurgeEmptiesMeansTheAccountHasScores(string table)
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        var withOneRow = await _seed.SeedUserAsync();
        var withNone = await _seed.SeedUserAsync();
        var notAskedAbout = await _seed.SeedUserAsync();
        await Plant(table, chart, withOneRow, notAskedAbout);

        var withScores = await _reader.GetAccountsWithScores(new[] { withNone, withOneRow });

        Assert.Equal(new[] { withOneRow }, withScores);
    }

    [Fact]
    [Trait("Verifies", "PURGE-011")]
    public async Task HoweverManyAccountsAreAskedAboutTheOneWithScoresIsFound()
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        var withPlays = await _seed.SeedUserAsync();
        await Plant(nameof(ScoreEventJournalEntity), chart, withPlays);

        var withScores = await _reader.GetAccountsWithScores(
            Enumerable.Range(0, 3000).Select(_ => Guid.NewGuid()).Append(withPlays).ToArray());

        Assert.Equal(new[] { withPlays }, withScores);
        Assert.Empty(await _reader.GetAccountsWithScores(Array.Empty<Guid>()));
    }

    private async Task Plant(string table, Guid chart, params Guid[] players)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(players.Select(player => Row(table, chart, player)));
        await database.SaveChangesAsync();
    }

    private static object Row(string table, Guid chart, Guid player)
    {
        return table switch
        {
            nameof(ScoreEventJournalEntity) => new ScoreEventJournalEntity
            {
                Id = Guid.NewGuid(), EventId = Guid.NewGuid(), UserId = player, ChartId = chart,
                MixId = TestDataSeeder.PhoenixMixId, OccurredAt = Now, Source = "t"
            },
            nameof(PhoenixRecordStatsEntity) => new PhoenixRecordStatsEntity
            {
                UserId = player, ChartId = chart, MixId = TestDataSeeder.PhoenixMixId
            },
            nameof(PhoenixRecordEntity) => new PhoenixRecordEntity
            {
                Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = TestDataSeeder.PhoenixMixId,
                SeasonId = ASeason, RecordedDate = Now
            },
            nameof(BestAttemptEntity) => new BestAttemptEntity
            {
                Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = TestDataSeeder.PhoenixMixId,
                RecordedDate = Now, LetterGrade = "A"
            },
            nameof(ScoreSessionEntity) => new ScoreSessionEntity
            {
                Id = Guid.NewGuid(), UserId = player, MixId = TestDataSeeder.PhoenixMixId, Source = "t",
                StartedAt = Now, LastActivityAt = Now
            },
            _ => throw new ArgumentOutOfRangeException(nameof(table), table,
                "The purge empties a table this test has no row for: add one, and see that the reader finds it.")
        };
    }
}
