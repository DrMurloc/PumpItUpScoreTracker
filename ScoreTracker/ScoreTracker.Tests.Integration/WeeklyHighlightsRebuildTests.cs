using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class WeeklyHighlightsRebuildTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Week1 = new(2026, 7, 5, 16, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Week2 = new(2026, 7, 12, 16, 30, 0, TimeSpan.Zero);
    private readonly SqlServerFixture _fixture;

    public WeeklyHighlightsRebuildTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFOfficialSnapshotRepository Snapshots() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
    private EFOfficialRecordRepository Records() => new(_fixture.DbContextFactory);
    private EFOfficialPlayerIdentityRepository Identity() => new(_fixture.DbContextFactory);

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    private static IDateTimeOffsetAccessor Clock()
    {
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Week2.AddDays(1));
        return clock.Object;
    }

    private Task Rebuild() =>
        new LeaderboardSweepSaga(Mock.Of<IOfficialSiteClient>(), Snapshots(), Records(), Identity(),
                Mock.Of<IChartRepository>(), Mock.Of<ITierListRepository>(), Clock(), new AccountLanguage(), Mock.Of<IBus>(),
                Mock.Of<IMediator>(), NullLogger<LeaderboardSweepSaga>.Instance)
            .Consume(Message(new RebuildWeeklyHighlightsCommand(MixEnum.Phoenix2)));

    private Task RollUp(string tag, Guid chartId, int score)
    {
        var user = new User(Guid.NewGuid(), Name.From("Player"), true, Name.From(tag),
            new Uri("https://example.invalid/player.png"), null);
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetVerifiedRecordActivity(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { (user.Id, Week2) });
        scores.Setup(s => s.GetVerifiedBests(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (user.Id, new RecordedPhoenixScore(chartId, PhoenixScore.From(score), null, false, Week2,
                    "officialImport"))
            });
        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetPublicUsersWithGameTag(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });
        return new SupplementRollupSaga(Snapshots(), Records(), Identity(), scores.Object, stats.Object,
                users.Object, new MemoryCache(new MemoryCacheOptions()), Clock(),
                NullLogger<SupplementRollupSaga>.Instance)
            .Consume(Message(new RollUpSupplementedLeaderboardsCommand(MixEnum.Phoenix2)));
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    [Trait("Verifies", "OFFICIAL-017")]
    [Trait("Verifies", "OFFICIAL-018")]
    public async Task ARebuildAndThenARollUpPutAStoredWeeksDebutsRight()
    {
        var ct = CancellationToken.None;
        var snapshots = Snapshots();
        var chart = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "District 1 D26",
            Guid.NewGuid(), "Double", 26, ct);
        var ranking = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, "PUMBILITY", null, null,
            null, ct);
        var players = (await snapshots.EnsurePlayers(MixEnum.Phoenix2,
                new[] { "REGULAR#1", "RANKED#2", "OURS#3" }.Select(tag => (tag, (Uri?)null)).ToArray(), Week1, ct))
            .Select(p => p.Id).ToArray();
        var (regular, ranked, ours) = (players[0], players[1], players[2]);

        var firstWeek = await snapshots.CreateRun(MixEnum.Phoenix2, true, Week1, ct);
        await snapshots.WritePlacements(firstWeek, new[]
        {
            new PlacementRow(chart.Id, regular, 1, 990000m),
            new PlacementRow(chart.Id, ours, 2, 950000m, true),
            new PlacementRow(ranking.Id, ranked, 1, 15000m)
        }, ct);
        await snapshots.Seal(firstWeek, Week1.AddMinutes(55), ct);
        var stored = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, ct);
        await snapshots.WritePlacements(stored, new[]
        {
            new PlacementRow(chart.Id, regular, 1, 991000m),
            new PlacementRow(chart.Id, ranked, 2, 980000m),
            new PlacementRow(ranking.Id, ranked, 1, 15100m)
        }, ct);
        await snapshots.Seal(stored, Week2.AddMinutes(55), ct);
        foreach (var supplemented in new[] { false, true })
            await Records().WriteHighlights(stored, MixEnum.Phoenix2, new[]
            {
                new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, 0, null, 2, 1, 1)
            }, supplemented, ct);

        await Rebuild();
        await RollUp("OURS#3", chart.ChartId!.Value, 951000);

        foreach (var supplemented in new[] { false, true })
        {
            var highlights = await Records().GetHighlights(stored, supplemented, ct);
            Assert.Equal(ranked, Assert.Single(highlights, h => h.Kind == HighlightKinds.Debut).PlayerId);
            Assert.Equal(1, Assert.Single(highlights, h => h.Kind == HighlightKinds.WeeklyPulse).Level);
        }
    }
}
