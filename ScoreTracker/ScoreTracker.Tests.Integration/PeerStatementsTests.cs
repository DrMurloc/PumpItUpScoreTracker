using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Infrastructure.Entities;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PeerStatementsTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset LongAgo = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Phoenix2 = MixIds.For(MixEnum.Phoenix2);

    private readonly Guid _me = Guid.NewGuid();
    private readonly Guid _world = Guid.NewGuid();

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "PEERS-022")]
    [InlineData(2, 50, true, 14, 3, 15, 3)]
    [InlineData(9, 54, true, 14, 3, 15, 3)]
    [InlineData(2, 50, false, 15, 3, 7, 0)]
    [InlineData(9, 54, false, 15, 3, 7, 0)]
    public async Task YourPeersAndScoreColorsTakeAFewStatementsHoweverManyPeersAndCharts(int players, int charts, bool isEverybodyTicked, int peersAtFirst, int peersAgain, int colorsAtFirst, int colorsAgain)
    {
        await PeersWithScoresAsync(players, charts);
        var ticked = isEverybodyTicked ? new PeerSourceSelection(true, true, true, new HashSet<Guid> { _world }) : PeerSourceSelection.Default;
        await using var setup = Site();
        await setup.Send(new SaveUserUiSettingCommand(PeerSourceSelection.SettingKey, ticked.Serialize()));
        var fifty = new GetTop50ForPlayerQuery(_me, null, 50, MixEnum.Phoenix2);
        var scores = (await setup.Send(fifty)).Select(best => new ScoreOnChart(best.ChartId, (int)best.Score!.Value)).ToArray();
        Assert.Equal(50, scores.Length);
        var inCounts = new GetMyPeersInCountsQuery(MixEnum.Phoenix2, scores, ticked);
        Assert.Equal(players + 1, (await setup.Send(inCounts)).OnChart!.Crowds.Sum(crowd => crowd.Players));

        var yourPeers = await StatementsAsync(async site =>
        {
            await site.Send(fifty);
            await site.Send(inCounts);
        });
        var scoreColors = await StatementsAsync(async site =>
        {
            await site.Send(new GetChartsQuery(MixEnum.Phoenix2));
            await site.Send(new GetPhoenixRecordsQuery(_me, MixEnum.Phoenix2));
            await site.Send(new GetPeerStandingsQuery(MixEnum.Phoenix2, scores.Select(score => score.ChartId).ToArray()));
        });

        Assert.Equal((peersAtFirst, peersAgain, colorsAtFirst, colorsAgain), (yourPeers.AtFirst, yourPeers.Again, scoreColors.AtFirst, scoreColors.Again));
    }

    private TheSite Site() => new(fixture) { Player = new User(_me, "NIGHTJAR", true, null, new Uri("https://example.invalid/avatar.png"), null) };

    private async Task<(int AtFirst, int Again)> StatementsAsync(Func<TheSite, Task> ask)
    {
        await using var site = Site();
        await site.Send(new GetChartsQuery(MixEnum.Phoenix2));
        await site.Send(new GetPhoenixRecordsQuery(_me, MixEnum.Phoenix2));
        return ((await site.Statements(() => ask(site))).Count, (await site.Statements(() => ask(site))).Count);
    }

    private async Task PeersWithScoresAsync(int players, int charts)
    {
        await new TestDataSeeder(fixture.DbContextFactory).EnsureMixAsync(Phoenix2);
        var peers = Enumerable.Range(0, players).Select(_ => Guid.NewGuid()).ToArray();
        var farAway = Guid.NewGuid();
        var everybody = peers.Append(_me).ToArray();
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(everybody.Append(farAway).Select((id, at) => new UserEntity { Id = id, Name = $"Player {at}", IsPublic = true, ProfileImage = "https://example.invalid/avatar.png", ClaimsInvalidatedAt = LongAgo }));
        database.AddRange(everybody.Select(id => new PlayerStatsEntity { UserId = id, MixId = Phoenix2, TotalRating = 17_000, SkillRating = 17_000, SinglesRating = 17_000, AverageSkillScore = 985_000, ClearCount = 20, HighestLevel = 22, CompetitiveLevel = 21.5, SinglesCompetitiveLevel = 21.5 }));
        database.Add(new RivalEntity { Id = Guid.NewGuid(), OwnerUserId = _me, TargetUserId = peers[0], AddedAt = LongAgo });
        database.Add(new CommunityEntity { Id = _world, Name = "World", PrivacyType = "Public", DefaultAdminPermissions = 0 });
        database.AddRange(everybody.Append(farAway).Select(id => new CommunityMembershipEntity { Id = Guid.NewGuid(), CommunityId = _world, UserId = id }));
        for (var at = 0; at < charts; at++)
        {
            var (song, chart) = (Guid.NewGuid(), Guid.NewGuid());
            database.Add(new SongEntity { Id = song, Name = $"Song {at}", ImagePath = "https://example.invalid/song.png", Type = "Arcade" });
            database.Add(new ChartEntity { Id = chart, SongId = song, OriginalMixId = Phoenix2, Level = 20, Type = "Single" });
            database.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart, MixId = Phoenix2, Level = 20 });
            database.AddRange(everybody.Select((id, rank) => new PhoenixRecordEntity { Id = Guid.NewGuid(), UserId = id, ChartId = chart, MixId = Phoenix2, RecordedDate = LongAgo, Score = 987_654 - 1_111 * rank, IsBroken = rank % 7 == 6 && id != _me }));
        }

        await database.SaveChangesAsync();
    }
}
