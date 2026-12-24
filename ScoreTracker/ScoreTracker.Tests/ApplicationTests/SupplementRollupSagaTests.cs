using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SupplementRollupSagaTests
{
    private const int SnapshotId = 12;
    private const int BoardId = 5;
    private static readonly Guid ChartId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PublicUser = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PrivateUser = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private sealed record Fixture(
        Mock<IOfficialSnapshotRepository> Snapshots,
        Mock<IScoreReader> Scores,
        Mock<IOfficialRecordRepository> Records,
        Mock<IOfficialPlayerIdentityRepository> Identity,
        SupplementRollupSaga Saga)
    {
        public List<PlacementRow> Written { get; } = new();
        public List<PlacementRow> Stored { get; } = new();
        public List<HighlightRow> Highlights { get; } = new();
    }

    private static Fixture Arrange(
        IEnumerable<PlayerDimension>? players = null,
        IEnumerable<User>? users = null,
        IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>? ledger = null,
        IEnumerable<PlacementRow>? official = null,
        IEnumerable<BoardDimension>? boards = null,
        IEnumerable<(Guid, DateTimeOffset)>? activity = null,
        bool hasSealed = true)
    {
        var snapshots = new Mock<IOfficialSnapshotRepository>();
        snapshots.Setup(s => s.GetLatestSealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasSealed
                ? new SnapshotRun(SnapshotId, DateTimeOffset.Now, DateTimeOffset.Now, false, "Sealed", 1, 1, 0, null)
                : null);
        snapshots.Setup(s => s.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerDimension>());
        snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((boards ?? new[]
            {
                new BoardDimension(BoardId, LeaderboardTypes.Chart, "Some Song S20", ChartId, "Single", 20)
            }).ToArray());
        snapshots.Setup(s => s.GetPlacementsInPieces(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((official ?? Array.Empty<PlacementRow>()).ToArray());
        snapshots.Setup(s => s.GetSeenPlayerIds(It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<PlacementScope>(),
                It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int>());
        snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnapshotRun?)null);
        snapshots.Setup(s => s.AnySupplementedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        identity.Setup(i => i.EnsureGameTagLinks(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<(string Username, Guid UserId)>>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<(string Username, Guid UserId)> pairs,
                    DateTimeOffset _, CancellationToken _) =>
                (players ?? pairs.Select((p, i) => Linked(i + 1, p.UserId)).ToArray()).ToArray());

        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetVerifiedRecordActivity(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                (activity ?? new[] { (PublicUser, DateTimeOffset.Now) })
                .Where(a => ids.Contains(a.Item1)).Select(a => (a.Item1, a.Item2)).ToArray());
        scores.Setup(s => s.GetVerifiedBests(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                (ledger ?? new[] { (PublicUser, Best(970_000)) }).Where(l => ids.Contains(l.UserId)).ToArray());

        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());

        var userReader = new Mock<IUserReader>();
        userReader.Setup(u => u.GetPublicUsersWithGameTag(It.IsAny<CancellationToken>()))
            .ReturnsAsync((users ?? new[] { Person(PublicUser, true) }).ToArray());

        var records = new Mock<IOfficialRecordRepository>();
        records.Setup(r => r.GetHighlights(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HighlightRow>());

        var fixture = new Fixture(snapshots, scores, records, identity, new SupplementRollupSaga(snapshots.Object,
            records.Object, identity.Object, scores.Object, stats.Object, userReader.Object,
            new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(DateTimeOffset.Now).Object,
            NullLogger<SupplementRollupSaga>.Instance));

        snapshots.Setup(s => s.ReplaceSupplemented(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<PlacementRow>>(),
                It.IsAny<IReadOnlyCollection<PlacementRow>>(), It.IsAny<CancellationToken>()))
            .Callback((int _, IReadOnlyCollection<PlacementRow> stored, IReadOnlyCollection<PlacementRow> wanted,
                CancellationToken _) =>
            {
                fixture.Stored.AddRange(stored);
                fixture.Written.AddRange(wanted);
            })
            .ReturnsAsync(1);
        records.Setup(r => r.ReplaceHighlights(It.IsAny<int>(), It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<HighlightRow>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback((int _, MixEnum _, IReadOnlyCollection<HighlightRow> rows, bool _, CancellationToken _) =>
                fixture.Highlights.AddRange(rows))
            .Returns(Task.CompletedTask);

        return fixture;
    }

    private static PlayerDimension Linked(int id, Guid? userId, DateTimeOffset lastSeen = default) =>
        new(id, $"PLAYER{id}#0001", null, userId, lastSeen);

    private static User Person(Guid id, bool isPublic, string? tag = "TAG") =>
        new(id, Name.From($"user-{id:N}"), isPublic, tag == null ? (Name?)null : Name.From(tag),
            new Uri("https://example.test/a.png"), null);

    private static RecordedPhoenixScore Best(int score) =>
        new(ChartId, PhoenixScore.From(score), null, false, DateTimeOffset.Now, "officialImport");

    private static ConsumeContext<RollUpSupplementedLeaderboardsCommand> Context(
        MixEnum mix = MixEnum.Phoenix2)
    {
        var ctx = new Mock<ConsumeContext<RollUpSupplementedLeaderboardsCommand>>();
        ctx.SetupGet(c => c.Message).Returns(new RollUpSupplementedLeaderboardsCommand(mix));
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    [Fact]
    [Trait("Verifies", "SUPPL-007")]
    public async Task ALinkedPublicPlayerLandsOnTheBoardBelowTheOfficialRows()
    {
        var f = Arrange(official: new[] { new PlacementRow(BoardId, 90, 1, 990_000) });

        await f.Saga.Consume(Context());

        var row = Assert.Single(f.Written);
        Assert.Equal(1, row.PlayerId);
        Assert.Equal(2, row.Place);
        Assert.True(row.IsSupplemented);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task APrivateAccountContributesNothing()
    {
        var f = Arrange(
            players: new[] { Linked(1, PrivateUser) },
            users: new[] { Person(PrivateUser, false) },
            ledger: new[] { (PrivateUser, Best(970_000)) });

        await f.Saga.Consume(Context());

        Assert.Empty(f.Written);
        f.Scores.Verify(s => s.GetVerifiedBests(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task AnAccountWithNoGameTagContributesNothing()
    {
        var f = Arrange(users: new[] { Person(PublicUser, true, null) });

        await f.Saga.Consume(Context());

        Assert.Empty(f.Written);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task APlayerTheMirrorHasNeverSeenIsGivenARowAndPublished()
    {
        var f = Arrange();

        await f.Saga.Consume(Context());

        f.Identity.Verify(i => i.EnsureGameTagLinks(It.IsAny<MixEnum>(),
                It.Is<IReadOnlyCollection<(string Username, Guid UserId)>>(p => p.Any(x => x.UserId == PublicUser)),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Single(f.Written);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-009")]
    public async Task ARollUpReplacesTheRowsAnEarlierOneLeftOnTheWeek()
    {
        var earlier = new PlacementRow(BoardId, 77, 2, 960_000, true);
        var f = Arrange(official: new[] { new PlacementRow(BoardId, 90, 1, 990_000), earlier });

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.ReplaceSupplemented(SnapshotId, It.IsAny<IReadOnlyCollection<PlacementRow>>(),
            It.IsAny<IReadOnlyCollection<PlacementRow>>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains(earlier, f.Stored);
        var row = Assert.Single(f.Written);
        Assert.Equal((1, 2), (row.PlayerId, row.Place));
    }

    [Fact]
    [Trait("Verifies", "SUPPL-005")]
    public async Task NothingHappensBeforeTheFirstSealedSnapshot()
    {
        var f = Arrange(hasSealed: false);

        await f.Saga.Consume(Context());

        Assert.Empty(f.Written);
        f.Snapshots.Verify(s => s.ReplaceSupplemented(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<PlacementRow>>(),
            It.IsAny<IReadOnlyCollection<PlacementRow>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-009")]
    public async Task TheHighlightsPassIsMarkedSupplementedAndNeverTouchesTheRecordBooks()
    {
        var f = Arrange();

        await f.Saga.Consume(Context());

        f.Records.Verify(r => r.ReplaceHighlights(SnapshotId, It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyCollection<HighlightRow>>(), true, It.IsAny<CancellationToken>()), Times.Once);
        f.Records.Verify(r => r.UpsertBoardRecords(It.IsAny<IReadOnlyCollection<BoardRecordRow>>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Records.Verify(r => r.UpsertFolderRecords(It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyCollection<FolderRecordRow>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-010")]
    public async Task TheFirstEverRollUpIsItsOwnBaselineAndStaysSilent()
    {
        var f = Arrange(official: new[] { new PlacementRow(BoardId, 90, 1, 990_000) });
        f.Snapshots.Setup(s => s.AnySupplementedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await f.Saga.Consume(Context());

        Assert.NotEmpty(f.Written);
        Assert.Empty(f.Highlights);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    [Trait("Verifies", "OFFICIAL-017")]
    public async Task APlayerKnownOnlyFromTheRankingDebutsInTheSupplementedReadingToo()
    {
        const int rankingId = BoardId + 1;
        const int ranked = 90;
        var f = Arrange(boards: new[]
        {
            new BoardDimension(BoardId, LeaderboardTypes.Chart, "Some Song S20", ChartId, "Single", 20),
            new BoardDimension(rankingId, LeaderboardTypes.Rating, "PUMBILITY", null, null, null)
        });
        f.Snapshots.Setup(s => s.GetSealedBefore(MixEnum.Phoenix2, SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(SnapshotId - 1, DateTimeOffset.Now, DateTimeOffset.Now, false, "Sealed", 1,
                1, 0, null));
        f.Snapshots.Setup(s => s.GetPlacementsInPieces(SnapshotId - 1, It.IsAny<IReadOnlyCollection<int>>(),
                PlacementScope.IncludingSupplemented, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new PlacementRow(rankingId, ranked, 1, 15_000m) });
        f.Snapshots.Setup(s => s.GetPlacementsInPieces(SnapshotId, It.IsAny<IReadOnlyCollection<int>>(),
                PlacementScope.IncludingSupplemented, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlacementRow(rankingId, ranked, 1, 15_000m), new PlacementRow(BoardId, ranked, 1, 990_000)
            });

        await f.Saga.Consume(Context());

        Assert.Equal(ranked, Assert.Single(f.Highlights, h => h.Kind == HighlightKinds.Debut).PlayerId);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task AContestedGameTagGoesToTheMostRecentlyScoringAccount()
    {
        var other = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var f = Arrange(
            activity: new[]
            {
                (PublicUser, new DateTimeOffset(2026, 7, 19, 0, 0, 0, TimeSpan.Zero)),
                (other, new DateTimeOffset(2026, 8, 4, 0, 0, 0, TimeSpan.Zero))
            },
            users: new[] { Person(PublicUser, true), Person(other, true) },
            ledger: new[] { (PublicUser, Best(970_000)), (other, Best(960_000)) });

        await f.Saga.Consume(Context());

        f.Identity.Verify(i => i.EnsureGameTagLinks(It.IsAny<MixEnum>(),
                It.Is<IReadOnlyCollection<(string Username, Guid UserId)>>(
                    p => p.Count == 1 && p.Single().UserId == other),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task APrivateAccountDoesNotYieldItsTagToAnotherClaimant()
    {
        var other = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var f = Arrange(
            activity: new[]
            {
                (PublicUser, new DateTimeOffset(2026, 7, 19, 0, 0, 0, TimeSpan.Zero)),
                (other, new DateTimeOffset(2026, 8, 4, 0, 0, 0, TimeSpan.Zero))
            },
            users: new[] { Person(PublicUser, true), Person(other, false) },
            ledger: new[] { (PublicUser, Best(970_000)) });

        await f.Saga.Consume(Context());

        f.Identity.Verify(i => i.EnsureGameTagLinks(It.IsAny<MixEnum>(),
                It.Is<IReadOnlyCollection<(string Username, Guid UserId)>>(
                    p => p.Count == 1 && p.Single().UserId == PublicUser),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-007")]
    public async Task TwoBoardsForOneChartResolveToTheNewestRow()
    {
        var f = Arrange(boards: new[]
        {
            new BoardDimension(BoardId, LeaderboardTypes.Chart, "Old Name S20", ChartId, "Single", 20),
            new BoardDimension(BoardId + 5, LeaderboardTypes.Chart, "New Name S20", ChartId, "Single", 20)
        });

        await f.Saga.Consume(Context());

        Assert.Equal(BoardId + 5, Assert.Single(f.Written).LeaderboardId);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-007")]
    public async Task AScoreOnAChartWithNoMirroredBoardIsDropped()
    {
        var elsewhere = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var f = Arrange(ledger: new[]
        {
            (PublicUser, new RecordedPhoenixScore(elsewhere, PhoenixScore.From(980_000), null, false,
                DateTimeOffset.Now, "officialImport"))
        });

        await f.Saga.Consume(Context());

        Assert.Empty(f.Written);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task TheHourlyLookRollsUpAWeekThatIsMissingItsHighlights()
    {
        var f = Arrange();

        await f.Saga.Consume(HourlyLook());

        Assert.Single(f.Written);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task TheHourlyLookLeavesAFinishedWeekAlone()
    {
        var f = Arrange();
        f.Records.Setup(r => r.GetHighlights(SnapshotId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, 0, null, 1, 2, 3)
            });

        await f.Saga.Consume(HourlyLook());

        VerifyNothingRolledUp(f);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task TheHourlyLookLeavesAMixThatWasNeverRolledUpAlone()
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.AnySupplementedBefore(It.IsAny<MixEnum>(), SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await f.Saga.Consume(HourlyLook());

        VerifyNothingRolledUp(f);
    }

    [Fact]
    public async Task ARollUpThatFailsPassesTheErrorOnAndKeepsTheHighlights()
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.ReplaceSupplemented(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<PlacementRow>>(),
                It.IsAny<IReadOnlyCollection<PlacementRow>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(() => f.Saga.Consume(Context()));

        f.Records.Verify(r => r.ReplaceHighlights(It.IsAny<int>(), It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyCollection<HighlightRow>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task ThePressTheSealAndTheHourlyLookWaitForEachOther()
    {
        var busy = 0;
        var mostAtOnce = 0;
        using var finished = new CountdownEvent(3);
        var snapshots = new Mock<IOfficialSnapshotRepository>();
        snapshots.Setup(s => s.GetLatestSealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            mostAtOnce = Math.Max(mostAtOnce, Interlocked.Increment(ref busy));
            await Task.Delay(TimeSpan.FromMilliseconds(100));
            Interlocked.Decrement(ref busy);
            finished.Signal();
            return null;
        });
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddMemoryCache()
            .AddTransient(_ => snapshots.Object)
            .AddTransient(_ => Mock.Of<IOfficialRecordRepository>())
            .AddTransient(_ => Mock.Of<IOfficialPlayerIdentityRepository>())
            .AddTransient(_ => Mock.Of<IScoreReader>())
            .AddTransient(_ => Mock.Of<IPlayerStatsReader>())
            .AddTransient(_ => Mock.Of<IUserReader>())
            .AddTransient(_ => Mock.Of<IDateTimeOffsetAccessor>())
            .AddMassTransit(x =>
            {
                x.AddOfficialMirrorConsumers();
                x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context,
                    new KebabCaseEndpointNameFormatter(false)));
            })
            .BuildServiceProvider();
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        await Task.WhenAll(bus.Publish(new RollUpSupplementedLeaderboardsCommand(MixEnum.Phoenix2)),
            bus.Publish(new OfficialSnapshotSealedEvent(MixEnum.Phoenix2, false)),
            bus.Publish(new FinishSupplementedRollUpCommand(MixEnum.Phoenix2)));

        Assert.True(await Task.Run(() => finished.Wait(TimeSpan.FromSeconds(30))), "Not every message was picked up.");
        await bus.StopAsync();
        Assert.Equal(1, mostAtOnce);
    }

    private static void VerifyNothingRolledUp(Fixture f) =>
        f.Snapshots.Verify(s => s.ReplaceSupplemented(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<PlacementRow>>(),
            It.IsAny<IReadOnlyCollection<PlacementRow>>(), It.IsAny<CancellationToken>()), Times.Never);

    private static ConsumeContext<FinishSupplementedRollUpCommand> HourlyLook()
    {
        var context = new Mock<ConsumeContext<FinishSupplementedRollUpCommand>>();
        context.SetupGet(c => c.Message).Returns(new FinishSupplementedRollUpCommand(MixEnum.Phoenix2));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
