using Microsoft.EntityFrameworkCore;
using ScoreTracker.Application.Commands;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class DeletingMyDataTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastRotation = new(2026, 12, 7, 5, 0, 0, TimeSpan.Zero);
    private static readonly MixEnum[] Mixes = [MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2];

    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);
    private Guid _me;
    private Guid _somebodyElse;
    private Guid _chart;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        (_me, _somebodyElse, _chart) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedPhoenixChartAsync(20));
        foreach (var mix in Mixes) await _seed.EnsureMixAsync(MixIds.For(mix));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [Trait("Verifies", "BEST-013")]
    [Trait("Verifies", "DELDATA-009")]
    [InlineData(MixEnum.XX, ScoreDeletionItems.Everything, "records record-stats plays best")]
    [InlineData(MixEnum.Phoenix, ScoreDeletionItems.Everything, "records record-stats plays best stats title")]
    [InlineData(MixEnum.Phoenix2, ScoreDeletionItems.BestScores, "records record-stats best stats title")]
    [InlineData(MixEnum.Phoenix2, ScoreDeletionItems.PlayHistory, "plays")]
    public async Task ADeleteTakesWhatIsTickedOnTheMixesChosenAndNothingOfAnotherMixOrAnotherPlayer(MixEnum chosen, ScoreDeletionItems ticked, string goes)
    {
        await PlantAsync(Mixes.SelectMany(mix => new[] { _me, _somebodyElse }.SelectMany(player => ScoresOf(player, MixIds.For(mix)))));
        var before = await ScoresKeptAsync();
        await using var site = new TheSite(fixture) { Now = Now };

        await site.Send(new WipeUserScoresCommand(_me, [chosen], ticked));

        var gone = goes.Split(' ').Select(what => $"{what} of mine on {chosen}").ToArray();
        Assert.Equal(before.Where(row => row.EndsWith($"mine on {chosen}", StringComparison.Ordinal) && gone.Contains(row)), before.Except(await ScoresKeptAsync()));
        Assert.Equal(2 * Mixes.Length * 6, before.Count);
    }

    private object[] ScoresOf(Guid player, Guid mix) =>
    [
        new PhoenixRecordEntity { Id = Guid.NewGuid(), UserId = player, ChartId = _chart, MixId = mix, RecordedDate = Now, Score = 950_000 },
        new PhoenixRecordStatsEntity { UserId = player, ChartId = _chart, MixId = mix },
        new ScoreEventJournalEntity { Id = Guid.NewGuid(), EventId = Guid.NewGuid(), UserId = player, ChartId = _chart, MixId = mix, OccurredAt = Now, Source = "t", Score = 950_000 },
        new BestAttemptEntity { Id = Guid.NewGuid(), UserId = player, ChartId = _chart, MixId = mix, RecordedDate = Now, LetterGrade = "S" },
        new PlayerStatsEntity { UserId = player, MixId = mix, ClearCount = 1 },
        new UserHighestTitleEntity { UserId = player, MixId = mix, TitleName = "Expert Lv. 1" }
    ];

    private async Task PlantAsync(IEnumerable<object> rows)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(rows);
        await database.SaveChangesAsync();
    }

    private async Task<IReadOnlyList<string>> ScoresKeptAsync()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return
        [
            .. Named("records", await database.Set<PhoenixRecordEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync()),
            .. Named("record-stats", await database.Set<PhoenixRecordStatsEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync()),
            .. Named("plays", await database.Set<ScoreEventJournalEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync()),
            .. Named("best", await database.Set<BestAttemptEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync()),
            .. Named("stats", await database.Set<PlayerStatsEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync()),
            .. Named("title", await database.Set<UserHighestTitleEntity>().Select(row => new Of(row.UserId, row.MixId)).ToArrayAsync())
        ];

        IEnumerable<string> Named(string what, IEnumerable<Of> rows) => rows.Select(row => $"{what} of {(row.Player == _me ? "mine" : "somebody else's")} on {Mixes.Single(mix => MixIds.For(mix) == row.Mix)}").Order(StringComparer.Ordinal);
    }

    private sealed record Of(Guid Player, Guid Mix);

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task WeeklyAndDailyStepEntriesGoWithTheirOwnTickAloneAlsoFromAFinishedWeekThatWasInMemory()
    {
        var phoenix = MixIds.For(MixEnum.Phoenix);
        foreach (var (player, score) in new[] { (_me, 990_000), (_somebodyElse, 980_000) })
            await PlantAsync(
            [
                new WeeklyUserEntry { UserId = player, ChartId = _chart, MixId = phoenix, Score = score, Plate = "SuperbGame" },
                new UserWeeklyPlacingEntity { UserId = player, ChartId = _chart, MixId = phoenix, Place = 1, ObtainedDate = LastRotation, Score = score },
                new DailyStepEntryEntity { UserId = player, ChartId = _chart, MixId = phoenix, Score = score },
                new UserDailyStepPlacingEntity { UserId = player, ChartId = _chart, MixId = phoenix, ForDate = LastRotation, Place = 1, Score = score }
            ]);
        await using var site = await TheSite.WithItsBus(fixture);
        site.Now = Now;
        Assert.Equal([(1, _me), (2, _somebodyElse)], await FinishedWeekAsync(site));

        await site.Get<IContributionDeletionRepository>().Delete(_me, ContributionDeletionItems.Everything & ~ContributionDeletionItems.WeeklyAndDailyStep);
        Assert.Equal((4, 4), (await EntriesOfAsync(_me), await EntriesOfAsync(_somebodyElse)));

        await site.Send(new DeleteMyContributionsCommand(_me, ContributionDeletionItems.WeeklyAndDailyStep));

        for (var i = 0; i < 300 && (await FinishedWeekAsync(site)).Count > 1; i++) await Task.Delay(100);
        Assert.Equal([(1, _somebodyElse)], await FinishedWeekAsync(site));
        Assert.Equal((0, 4), (await EntriesOfAsync(_me), await EntriesOfAsync(_somebodyElse)));
    }

    private static async Task<IReadOnlyList<(int Place, Guid Player)>> FinishedWeekAsync(TheSite site)
    {
        WeekView week = await site.Send(new GetWeekQuery(MixEnum.Phoenix, Week: DateOnly.FromDateTime(LastRotation.UtcDateTime)));
        return week.Boards.Single().Rows.Select(row => (row.Place, row.UserId)).ToArray();
    }

    private async Task<int> EntriesOfAsync(Guid player)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<WeeklyUserEntry>().CountAsync(row => row.UserId == player)
               + await database.Set<UserWeeklyPlacingEntity>().CountAsync(row => row.UserId == player)
               + await database.Set<DailyStepEntryEntity>().CountAsync(row => row.UserId == player)
               + await database.Set<UserDailyStepPlacingEntity>().CountAsync(row => row.UserId == player);
    }
}
