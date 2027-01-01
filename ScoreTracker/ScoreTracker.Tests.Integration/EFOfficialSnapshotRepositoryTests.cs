using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFOfficialSnapshotRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Week1 = new(2026, 7, 5, 16, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Week2 = new(2026, 7, 12, 16, 30, 0, TimeSpan.Zero);
    private readonly SqlServerFixture _fixture;

    public EFOfficialSnapshotRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFOfficialSnapshotRepository Snapshots() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
    private EFOfficialRecordRepository Records() => new(_fixture.DbContextFactory);
    private EFOfficialPlayerIdentityRepository Identity() => new(_fixture.DbContextFactory);

    private async Task<(int snapshotId, BoardDimension board, PlayerDimension alice, PlayerDimension bob)>
        SeedSealedSnapshot(DateTimeOffset at, decimal aliceScore = 995000, decimal bobScore = 990000)
    {
        var snapshots = Snapshots();
        var snapshotId = await snapshots.CreateRun(MixEnum.Phoenix2, false, at, CancellationToken.None);
        var board = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "District 1 D26",
            Guid.NewGuid(), "Double", 26, CancellationToken.None);
        var players = await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            new[] { ("alice", (Uri?)null), ("bob", (Uri?)null) }, at, CancellationToken.None);
        await snapshots.WritePlacements(snapshotId, new[]
        {
            new PlacementRow(board.Id, players[0].Id, 1, aliceScore),
            new PlacementRow(board.Id, players[1].Id, 2, bobScore)
        }, CancellationToken.None);
        await snapshots.Seal(snapshotId, at.AddMinutes(41), CancellationToken.None);
        return (snapshotId, board, players[0], players[1]);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-001")]
    [Trait("Verifies", "SWEEP-011")]
    public async Task UnsealedRunsAreInvisibleToLatestSealed()
    {
        var snapshots = Snapshots();
        var sealedRun = await SeedSealedSnapshot(Week1);
        await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, CancellationToken.None);

        var latest = await snapshots.GetLatestSealed(MixEnum.Phoenix2, CancellationToken.None);

        Assert.NotNull(latest);
        Assert.Equal(sealedRun.snapshotId, latest!.Id);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-001")]
    [Trait("Verifies", "SWEEP-011")]
    public async Task LatestSealedTracksTheNewestCompletedRunPerMix()
    {
        var first = await SeedSealedSnapshot(Week1);
        var second = await SeedSealedSnapshot(Week2);

        var latest = await Snapshots().GetLatestSealed(MixEnum.Phoenix2, CancellationToken.None);
        var phoenix = await Snapshots().GetLatestSealed(MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(second.snapshotId, latest!.Id);
        Assert.NotEqual(first.snapshotId, latest.Id);
        Assert.Null(phoenix);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-011")]
    public async Task TheLatestWeekIsReadOnceAndASealedOneIsTheCurrentWeekFromTheNextRead()
    {
        var ct = CancellationToken.None;
        var watch = new ReadWatch();
        var snapshots = new EFOfficialSnapshotRepository(watch.On(_fixture), new MemoryCache(new MemoryCacheOptions()));
        Assert.Null(await snapshots.GetLatestSealed(MixEnum.Phoenix2, ct));
        Assert.Null(await snapshots.GetLatestSealed(MixEnum.Phoenix, ct));
        watch.Reads.Clear();
        Assert.Null(await snapshots.GetLatestSealed(MixEnum.Phoenix2, ct));
        Assert.Empty(watch.Reads);

        foreach (var week in new[] { Week1, Week2 })
        {
            var run = await snapshots.CreateRun(MixEnum.Phoenix2, false, week, ct);
            await snapshots.Seal(run, week.AddMinutes(41), ct);
            Assert.Equal(run, (await snapshots.GetLatestSealed(MixEnum.Phoenix2, ct))!.Id);
        }

        Assert.Null(await snapshots.GetLatestSealed(MixEnum.Phoenix, ct));
    }

    [Fact]
    public async Task GetSealedBeforeReturnsTheDiffBaseline()
    {
        var first = await SeedSealedSnapshot(Week1);
        var second = await SeedSealedSnapshot(Week2);

        var baseline = await Snapshots()
            .GetSealedBefore(MixEnum.Phoenix2, second.snapshotId, CancellationToken.None);

        Assert.Equal(first.snapshotId, baseline!.Id);
        Assert.Null(await Snapshots().GetSealedBefore(MixEnum.Phoenix2, first.snapshotId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public async Task AFailedRunFinishedLaterTakesItsPlaceAmongTheWeeks()
    {
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        var week1 = await SeedSealedSnapshot(Week1);
        var sundayId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, ct);
        var tuesdayId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2.AddDays(2), ct);
        await snapshots.CreateRun(MixEnum.Phoenix, false, Week2, ct);

        var unfinished = await snapshots.GetUnfinishedRuns(MixEnum.Phoenix2, ct);

        Assert.Equal(new[] { sundayId, tuesdayId }, unfinished.Select(r => r.Id));
        Assert.Equal(Week2, unfinished[0].LastProgressAt);

        await snapshots.Seal(sundayId, Week2.AddMinutes(57), ct);
        var nextSundayId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2.AddDays(7), ct);

        Assert.Equal(sundayId, (await snapshots.GetLatestSealed(MixEnum.Phoenix2, ct))!.Id);
        Assert.Equal(week1.snapshotId, (await snapshots.GetSealedBefore(MixEnum.Phoenix2, sundayId, ct))!.Id);
        Assert.Equal(sundayId, (await snapshots.GetSealedBefore(MixEnum.Phoenix2, nextSundayId, ct))!.Id);
        Assert.Equal(new[] { tuesdayId, nextSundayId },
            (await snapshots.GetUnfinishedRuns(MixEnum.Phoenix2, ct)).Select(r => r.Id));
    }

    [Fact]
    public async Task TheSeenCheckAnswersForTheAskedPlayersFromFinishedWeeksOnly()
    {
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        var (_, board, alice, _) = await SeedSealedSnapshot(Week1);
        var carol = (await snapshots.EnsurePlayers(MixEnum.Phoenix2, new[] { ("carol", (Uri?)null) }, Week1,
            ct)).Single();
        var failedId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1.AddDays(2), ct);
        await snapshots.WritePlacements(failedId, new[] { new PlacementRow(board.Id, carol.Id, 1, 999000) }, ct);
        var currentId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, ct);
        var asked = Enumerable.Range(1_000_000, 600).Append(carol.Id).Append(alice.Id).ToArray();

        var seen = await snapshots.GetSeenPlayerIds(MixEnum.Phoenix2, currentId, PlacementScope.OfficialOnly,
            asked, ct);

        Assert.Equal(new[] { alice.Id }, seen);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    public async Task TheSeenCheckReadsChartBoardsAndNotTheRanking()
    {
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        var (weekId, _, alice, _) = await SeedSealedSnapshot(Week1);
        var ranking = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, "PUMBILITY", null, null,
            null, ct);
        var coOp = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "District 1 CO-OPx2",
            Guid.NewGuid(), "CoOp", 2, ct);
        var players = await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            new[] { ("carol", (Uri?)null), ("dave", (Uri?)null) }, Week1, ct);
        var (carol, dave) = (players[0], players[1]);
        await snapshots.WritePlacements(weekId, new[]
        {
            new PlacementRow(ranking.Id, alice.Id, 1, 15000m),
            new PlacementRow(ranking.Id, carol.Id, 2, 14000m),
            new PlacementRow(coOp.Id, dave.Id, 1, 990000m)
        }, ct);
        var currentId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, ct);

        var seen = await snapshots.GetSeenPlayerIds(MixEnum.Phoenix2, currentId, PlacementScope.OfficialOnly,
            new[] { alice.Id, carol.Id, dave.Id }, ct);

        Assert.Equal(new[] { alice.Id, dave.Id }.Order(), seen.Order());
    }

    [Fact]
    public async Task ChartBoardDepthsCountOneSnapshotsRowsInTheirScopeBoardByBoard()
    {
        var snapshots = Snapshots();
        var (week1Id, board, alice, _) = await SeedSealedSnapshot(Week1);
        var carol = (await snapshots.EnsurePlayers(MixEnum.Phoenix2, new[] { ("carol", (Uri?)null) }, Week1,
            CancellationToken.None)).Single();
        var rating = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, "PUMBILITY", null, null,
            null, CancellationToken.None);
        await snapshots.WritePlacements(week1Id, new[]
        {
            new PlacementRow(board.Id, carol.Id, 3, 950000, true),
            new PlacementRow(rating.Id, alice.Id, 1, 25000)
        }, CancellationToken.None);
        var week2Id = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, CancellationToken.None);
        await snapshots.WritePlacements(week2Id, new[] { new PlacementRow(board.Id, alice.Id, 1, 999000) },
            CancellationToken.None);

        var official = await snapshots.GetChartBoardDepths(week1Id, PlacementScope.OfficialOnly,
            CancellationToken.None);
        var supplemented = await snapshots.GetChartBoardDepths(week1Id, PlacementScope.IncludingSupplemented,
            CancellationToken.None);

        Assert.Equal(new ChartBoardDepth(board.Id, board.ChartId!.Value, 2, 990000m), Assert.Single(official));
        Assert.Equal(new ChartBoardDepth(board.Id, board.ChartId!.Value, 3, 950000m), Assert.Single(supplemented));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-015")]
    public async Task AWeeksEntryBarIsTheValueAtTheLastPlaceAskedAboutAndNotItsLowestRow()
    {
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        var ranking = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, "PUMBILITY", null, null,
            null, ct);
        var singles = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, "PUMBILITY Singles",
            null, null, null, ct);
        var players = await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            Enumerable.Range(1, 6).Select(i => ($"PLAYER#{i}", (Uri?)null)).ToArray(), Week1, ct);

        async Task<int> Week(int weeksLater, bool isSealed, params (int Place, decimal Score)[] rows)
        {
            var startedAt = Week1.AddDays(7 * weeksLater);
            var id = await snapshots.CreateRun(MixEnum.Phoenix2, false, startedAt, ct);
            await snapshots.WritePlacements(id, rows
                .Select((r, i) => new PlacementRow(ranking.Id, players[i].Id, r.Place, r.Score))
                .Append(new PlacementRow(ranking.Id, players[5].Id, 1, 99999m, true))
                .Append(new PlacementRow(singles.Id, players[0].Id, 1, 1m))
                .ToArray(), ct);
            if (isSealed) await snapshots.Seal(id, startedAt.AddMinutes(55), ct);
            return id;
        }

        var shortOfIt = await Week(0, true, (1, 15000m), (2, 14000m));
        var tiedOnIt = await Week(1, true, (1, 15100m), (2, 14100m), (3, 13100m), (3, 13100m));
        var tiedAcrossIt = await Week(2, true, (1, 15200m), (2, 14200m), (2, 14200m), (4, 12200m));
        var pastIt = await Week(3, true, (1, 15300m), (2, 14300m), (3, 13300m), (4, 12300m), (5, 11300m));
        await Week(4, false, (1, 15400m), (2, 14400m), (3, 13400m));

        var history = await snapshots.GetBoardFloorHistory(MixEnum.Phoenix2, "PUMBILITY", 3,
            PlacementScope.OfficialOnly, ct);

        Assert.Equal(new[]
        {
            (shortOfIt, 14000m, 2), (tiedOnIt, 13100m, 4), (tiedAcrossIt, 14200m, 3), (pastIt, 13300m, 3)
        }, history.Select(h => (h.SnapshotId, h.MinScore, h.Count)));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-002")]
    public async Task OnlyAFreshHeartbeatCountsAsALiveRun()
    {
        var snapshots = Snapshots();
        var snapshotId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1, CancellationToken.None);

        Assert.True(await snapshots.HasLiveRun(MixEnum.Phoenix2, Week1, CancellationToken.None));
        Assert.False(await snapshots.HasLiveRun(MixEnum.Phoenix2, Week1.AddMinutes(15), CancellationToken.None));

        await snapshots.UpdateProgress(snapshotId, "ChartBoards", 600, 10, 0, Week1.AddMinutes(20),
            CancellationToken.None);
        Assert.True(await snapshots.HasLiveRun(MixEnum.Phoenix2, Week1.AddMinutes(15), CancellationToken.None));

        await snapshots.Seal(snapshotId, Week1.AddMinutes(41), CancellationToken.None);
        Assert.False(await snapshots.HasLiveRun(MixEnum.Phoenix2, Week1.AddMinutes(15), CancellationToken.None));
    }

    [Fact]
    public async Task EnsureBoardIsIdempotentAndRefreshesChartAssociation()
    {
        var snapshots = Snapshots();
        var chartId = Guid.NewGuid();
        var first = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "Altale D24", null,
            "Double", 24, CancellationToken.None);
        var second = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "Altale D24", chartId,
            "Double", 24, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(chartId, second.ChartId);
        Assert.Single(await snapshots.GetBoards(MixEnum.Phoenix2, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-010")]
    public async Task EnsurePlayersKeepsStoredAvatarWhenIncomingIsNull()
    {
        var snapshots = Snapshots();
        var avatar = new Uri("https://example.invalid/alice.png");
        await snapshots.EnsurePlayers(MixEnum.Phoenix2, new[] { ("alice", (Uri?)avatar) }, Week1,
            CancellationToken.None);

        var second = await snapshots.EnsurePlayers(MixEnum.Phoenix2, new[] { ("alice", (Uri?)null) }, Week2,
            CancellationToken.None);

        Assert.Equal(avatar, second.Single().Avatar);
    }

    [Fact]
    public async Task RecordBooksRoundTripAndScopeByMix()
    {
        var records = Records();
        var board = await Snapshots().EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "Kugutsu D26",
            Guid.NewGuid(), "Double", 26, CancellationToken.None);
        await records.UpsertBoardRecords(new[] { new BoardRecordRow(board.Id, 998000, 3) },
            CancellationToken.None);
        await records.UpsertBoardRecords(new[] { new BoardRecordRow(board.Id, 1000000, 4) },
            CancellationToken.None);
        await records.UpsertFolderRecords(MixEnum.Phoenix2, new[] { new FolderRecordRow("Double", 26, 1000000, 4) },
            CancellationToken.None);

        var boardRecords = await records.GetBoardRecords(MixEnum.Phoenix2, CancellationToken.None);
        var folderRecords = await records.GetFolderRecords(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(1000000, boardRecords.Single().HighScore);
        Assert.Equal(4, boardRecords.Single().AchievedSnapshotId);
        Assert.Equal(1000000, folderRecords.Single().HighScore);
        Assert.Empty(await records.GetBoardRecords(MixEnum.Phoenix, CancellationToken.None));
    }

    [Fact]
    public async Task HighlightsRoundTripInKindThenSortOrder()
    {
        var (snapshotId, board, alice, bob) = await SeedSealedSnapshot(Week1);
        var records = Records();
        await records.WriteHighlights(snapshotId, MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.NewNumberOne, 1, alice.Id, bob.Id, board.Id, board.ChartId,
                "Double", 26, null, 995000, null, null),
            new HighlightRow(HighlightKinds.PumbilityMover, 1, bob.Id, null, null, null, null, null, null,
                17418.45m, 26, 18)
        }, false, CancellationToken.None);

        var highlights = await records.GetHighlights(snapshotId, false, CancellationToken.None);

        Assert.Equal(2, highlights.Count);
        var mover = highlights.Single(h => h.Kind == HighlightKinds.PumbilityMover);
        Assert.Equal(17418.45m, mover.Score);
        var newOne = highlights.Single(h => h.Kind == HighlightKinds.NewNumberOne);
        Assert.Equal(bob.Id, newOne.DethronedPlayerId);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-005")]
    public async Task LinkPlayerOverwritesThePreviousLink()
    {
        var identity = Identity();
        var firstUser = Guid.NewGuid();
        var secondUser = Guid.NewGuid();
        await identity.LinkPlayer(MixEnum.Phoenix2, "alice", firstUser, Week1, CancellationToken.None);

        await identity.LinkPlayer(MixEnum.Phoenix2, "alice", secondUser, Week2, CancellationToken.None);

        var players = await Snapshots().GetPlayers(MixEnum.Phoenix2, CancellationToken.None);
        Assert.Equal(secondUser, players.Single(p => p.Username == "alice").UserId);
    }

    [Fact]
    [Trait("Verifies", "RENAME-008")]
    public async Task MergePlayersRepointsHistoryDropsCollisionsAndDeletesTheOldRow()
    {
        var snapshots = Snapshots();
        var (week1Id, board, oldPlayer, survivor) = await SeedSealedSnapshot(Week1);
        var secondBoard = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "Altale D24",
            Guid.NewGuid(), "Double", 24, CancellationToken.None);
        var week2Id = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, CancellationToken.None);
        await snapshots.WritePlacements(week2Id, new[]
        {
            new PlacementRow(board.Id, oldPlayer.Id, 2, 995000),
            new PlacementRow(board.Id, survivor.Id, 1, 996000),
            new PlacementRow(secondBoard.Id, oldPlayer.Id, 5, 970000)
        }, CancellationToken.None);
        await snapshots.Seal(week2Id, Week2.AddMinutes(41), CancellationToken.None);

        await Identity().MergePlayers(oldPlayer.Id, survivor.Id, CancellationToken.None);

        var week2 = await snapshots.GetPlacements(week2Id, PlacementScope.OfficialOnly, CancellationToken.None);
        Assert.Equal(2, week2.Count);
        Assert.All(week2, p => Assert.Equal(survivor.Id, p.PlayerId));
        Assert.Equal(1, week2.Single(p => p.LeaderboardId == board.Id).Place);
        var week1 = await snapshots.GetPlacements(week1Id, PlacementScope.OfficialOnly, CancellationToken.None);
        Assert.All(week1.Where(p => p.Place == 1), p => Assert.Equal(survivor.Id, p.PlayerId));
        Assert.DoesNotContain(await snapshots.GetPlayers(MixEnum.Phoenix2, CancellationToken.None),
            p => p.Id == oldPlayer.Id);
    }

    [Fact]
    [Trait("Verifies", "RENAME-008")]
    public async Task MergePlayersKeepsThePublishedRowWhenASupplementedOneCollides()
    {
        var snapshots = Snapshots();
        var (_, board, oldPlayer, survivor) = await SeedSealedSnapshot(Week1);
        var week2Id = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2, CancellationToken.None);
        await snapshots.WritePlacements(week2Id, new[]
        {
            new PlacementRow(board.Id, oldPlayer.Id, 12, 980000),
            new PlacementRow(board.Id, survivor.Id, 400, 980000, IsSupplemented: true)
        }, CancellationToken.None);
        await snapshots.Seal(week2Id, Week2.AddMinutes(41), CancellationToken.None);

        await Identity().MergePlayers(oldPlayer.Id, survivor.Id, CancellationToken.None);

        var official = await snapshots.GetPlacements(week2Id, PlacementScope.OfficialOnly,
            CancellationToken.None);
        var kept = Assert.Single(official);
        Assert.Equal(survivor.Id, kept.PlayerId);
        Assert.Equal(12, kept.Place);
        Assert.Single(await snapshots.GetPlacements(week2Id, PlacementScope.IncludingSupplemented,
            CancellationToken.None));
    }

    private static RenameProposal Finding(string verdict = VanishVerdicts.Merge, int? newPlayerId = 22,
        int exactNonPg = 46) =>
        new(0, OldPlayerId: 11, newPlayerId, "OLDTAG", newPlayerId == null ? null : "NEWTAG", verdict,
            new RenameEvidence(50, 48, exactNonPg, 2, 0, 0, true), ProposalStatuses.Pending,
            CreatedSnapshotId: 1);

    [Fact]
    [Trait("Verifies", "RENAME-009")]
    public async Task MergingIntoADeletedPlayerMovesNothing()
    {
        var snapshots = Snapshots();
        var (week1Id, board, oldPlayer, doomed) = await SeedSealedSnapshot(Week1);
        var bystander = (await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            new[] { ("carol", (Uri?)null) }, Week1, CancellationToken.None)).Single();
        await Identity().MergePlayers(doomed.Id, bystander.Id, CancellationToken.None);

        var outcome = await Identity().MergePlayers(oldPlayer.Id, doomed.Id, CancellationToken.None);

        Assert.Equal(MergeOutcome.PlayerGone, outcome);
        var rows = await snapshots.GetPlacements(week1Id, PlacementScope.OfficialOnly,
            CancellationToken.None);
        Assert.Contains(rows, p => p.PlayerId == oldPlayer.Id && p.LeaderboardId == board.Id);
        Assert.DoesNotContain(rows, p => p.PlayerId == doomed.Id);
    }

    [Fact]
    [Trait("Verifies", "RENAME-009")]
    public async Task TwoTagsHeldByDifferentAccountsNeverMerge()
    {
        var snapshots = Snapshots();
        var (week1Id, _, oldPlayer, other) = await SeedSealedSnapshot(Week1);
        var identity = Identity();
        await identity.LinkPlayer(MixEnum.Phoenix2, "alice", Guid.NewGuid(), Week1, CancellationToken.None);
        await identity.LinkPlayer(MixEnum.Phoenix2, "bob", Guid.NewGuid(), Week1, CancellationToken.None);

        var outcome = await identity.MergePlayers(oldPlayer.Id, other.Id, CancellationToken.None);

        Assert.Equal(MergeOutcome.DifferentAccounts, outcome);
        Assert.Contains(await snapshots.GetPlacements(week1Id, PlacementScope.OfficialOnly,
            CancellationToken.None), p => p.PlayerId == oldPlayer.Id);
        Assert.NotNull(await snapshots.GetPlayerByUsername(MixEnum.Phoenix2, "alice", CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "RENAME-011")]
    public async Task ResolvedHistoryIsCappedButUnresolvedWorkIsNot()
    {
        var identity = Identity();
        var findings = Enumerable.Range(1, 260)
            .Select(i => Finding(newPlayerId: 1000 + i) with { OldPlayerId = i })
            .ToArray();
        await identity.WriteFindings(MixEnum.Phoenix2, findings, CancellationToken.None);
        var written = await identity.GetFindings(MixEnum.Phoenix2, true, CancellationToken.None);
        foreach (var f in written.Take(250))
            await identity.SetProposalStatus(f.Id, ProposalStatuses.AutoAccepted, CancellationToken.None);

        var desk = await identity.GetFindings(MixEnum.Phoenix2, false, CancellationToken.None);

        Assert.Equal(10, desk.Count(f => f.Status == ProposalStatuses.Pending));
        Assert.Equal(200, desk.Count(f => f.Status == ProposalStatuses.AutoAccepted));
    }

    [Fact]
    [Trait("Verifies", "RENAME-006")]
    public async Task WriteFindingsDeduplicatesRedetectedPairs()
    {
        var identity = Identity();
        await identity.WriteFindings(MixEnum.Phoenix2, new[] { Finding() }, CancellationToken.None);
        await identity.WriteFindings(MixEnum.Phoenix2,
            new[] { Finding() with { CreatedSnapshotId = 2 } }, CancellationToken.None);

        var findings = await identity.GetFindings(MixEnum.Phoenix2, true, CancellationToken.None);

        Assert.Single(findings);
        Assert.Equal(1, findings[0].CreatedSnapshotId);
    }

    [Fact]
    public async Task WriteFindingsReturnsWhatItWroteWithIdsAttached()
    {
        var written = await WriteOneFinding();

        Assert.NotEqual(0, written.Id);
        Assert.Equal(MixEnum.Phoenix2, written.Mix);
        Assert.Equal(VanishVerdicts.Merge, written.Verdict);
    }

    [Fact]
    [Trait("Verifies", "RENAME-006")]
    public async Task EvidenceSurvivesTheRoundTrip()
    {
        var written = await WriteOneFinding();

        var stored = (await Identity().GetProposal(written.Id, CancellationToken.None))!;

        Assert.Equal(new RenameEvidence(50, 48, 46, 2, 0, 0, true), stored.Evidence);
        Assert.Equal(VanishVerdicts.Merge, stored.Verdict);
    }

    [Fact]
    [Trait("Verifies", "RENAME-006")]
    public async Task ATagWithNoCandidateStoresWithoutOne()
    {
        var identity = Identity();
        await identity.WriteFindings(MixEnum.Phoenix2,
            new[] { Finding(VanishVerdicts.DroppedOff, null, 0) }, CancellationToken.None);

        var stored = Assert.Single(await identity.GetFindings(MixEnum.Phoenix2, true, CancellationToken.None));

        Assert.Null(stored.NewPlayerId);
        Assert.Null(stored.NewUsername);
        Assert.Equal(VanishVerdicts.DroppedOff, stored.Verdict);
    }

    [Fact]
    [Trait("Verifies", "RENAME-011")]
    public async Task ResolvedFindingsLeaveTheQueueButStayOnTheDesk()
    {
        var identity = Identity();
        var written = await WriteOneFinding();

        await identity.SetProposalStatus(written.Id, ProposalStatuses.AutoAccepted, CancellationToken.None);

        Assert.Empty(await identity.GetFindings(MixEnum.Phoenix2, true, CancellationToken.None));
        var all = Assert.Single(await identity.GetFindings(MixEnum.Phoenix2, false, CancellationToken.None));
        Assert.Equal(ProposalStatuses.AutoAccepted, all.Status);
    }

    private async Task<RenameProposal> WriteOneFinding() =>
        (await Identity().WriteFindings(MixEnum.Phoenix2, new[] { Finding() }, CancellationToken.None)).Single();

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    [Trait("Verifies", "SWEEP-011")]
    public async Task PlayerTimelineSpansSealedSnapshotsInOrderAndSkipsUnsealed()
    {
        var snapshots = Snapshots();
        var week1 = await SeedSealedSnapshot(Week1);
        var week2 = await SeedSealedSnapshot(Week2);
        var unsealedId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2.AddDays(1),
            CancellationToken.None);
        await snapshots.WritePlacements(unsealedId, new[]
        {
            new PlacementRow(week2.board.Id, week2.alice.Id, 1, 999000)
        }, CancellationToken.None);

        var timeline = await snapshots.GetPlayerTimeline(week2.alice.Id, PlacementScope.OfficialOnly, CancellationToken.None);

        Assert.Equal(2, timeline.Count);
        Assert.Equal(week1.snapshotId, timeline[0].SnapshotId);
        Assert.Equal(week2.snapshotId, timeline[1].SnapshotId);
        Assert.True(timeline[0].CompletedAt < timeline[1].CompletedAt);
        Assert.Equal(LeaderboardTypes.Chart, timeline[0].LeaderboardType);
        Assert.Equal(week2.board.ChartId, timeline[1].ChartId);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-020")]
    public async Task MissingChartsUpsertOncePerIdentityAndRefreshLastIdentified()
    {
        var snapshots = Snapshots();
        var sighting = new MissingChartSighting("Mystery Song", "Double", 27);
        await snapshots.UpsertMissingCharts(MixEnum.Phoenix2, new[] { sighting, sighting }, Week1,
            CancellationToken.None);
        await snapshots.UpsertMissingCharts(MixEnum.Phoenix2,
            new[] { sighting, new MissingChartSighting("Other Song", "Single", 24) }, Week2,
            CancellationToken.None);

        var inbox = await snapshots.GetMissingCharts(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(2, inbox.Count);
        var mystery = inbox.Single(m => m.SongName == "Mystery Song");
        Assert.Equal(Week1, mystery.FirstIdentified);
        Assert.Equal(Week2, mystery.LastIdentified);
        Assert.Empty(await snapshots.GetMissingCharts(MixEnum.Phoenix, CancellationToken.None));

        await snapshots.DeleteMissingChart(mystery.Id, CancellationToken.None);
        Assert.Single(await snapshots.GetMissingCharts(MixEnum.Phoenix2, CancellationToken.None));
    }

    [Fact]
    public async Task PopularityRoundTripsPerSnapshot()
    {
        var snapshots = Snapshots();
        var chartA = Guid.NewGuid();
        var chartB = Guid.NewGuid();
        var snapshotId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1, CancellationToken.None);
        await snapshots.WritePopularity(snapshotId, new[] { (chartA, 1), (chartB, 2) }, CancellationToken.None);

        var popularity = await snapshots.GetPopularity(snapshotId, CancellationToken.None);

        Assert.Equal(1, popularity.Single(p => p.ChartId == chartA).Place);
        Assert.Equal(2, popularity.Single(p => p.ChartId == chartB).Place);
    }

    [Fact]
    public async Task AveragePopularityIsOverEveryFinishedWeekThatRankedTheChart()
    {
        var snapshots = Snapshots();
        var always = Guid.NewGuid();
        var once = Guid.NewGuid();
        foreach (var (at, isFinished, places) in new[]
                 {
                     (Week1, true, new[] { (always, 4), (once, 9) }), (Week2, true, new[] { (always, 1) }),
                     (Week2.AddDays(7), false, new[] { (always, 300), (once, 300) })
                 })
        {
            var week = await snapshots.CreateRun(MixEnum.Phoenix2, false, at, CancellationToken.None);
            await snapshots.WritePopularity(week, places, CancellationToken.None);
            if (isFinished) await snapshots.Seal(week, at.AddMinutes(41), CancellationToken.None);
        }

        Assert.Equal(new Dictionary<Guid, double> { [always] = 2.5, [once] = 9 },
            await snapshots.GetAveragePopularity(MixEnum.Phoenix2, CancellationToken.None));
        Assert.Empty(await snapshots.GetAveragePopularity(MixEnum.Phoenix, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-004")]
    public async Task TagSearchMatchesPartOfATagAndCapsWhatItReturns()
    {
        var (snapshotId, _, _, _) = await SeedSealedSnapshot(Week1);

        var matched = await Snapshots()
            .SearchPlayersInSnapshot(snapshotId, "li", 10, CancellationToken.None);
        var capped = await Snapshots()
            .SearchPlayersInSnapshot(snapshotId, "b", 1, CancellationToken.None);

        Assert.Equal(new[] { "alice" }, matched.Select(p => p.Username));
        Assert.Single(capped);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-004")]
    public async Task TagSearchRanksAnExactTagThenAPrefixThenAnythingContainingTheTerm()
    {
        var snapshots = Snapshots();
        var snapshotId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1, CancellationToken.None);
        var board = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "District 1 D26",
            Guid.NewGuid(), "Double", 26, CancellationToken.None);
        var players = await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            new[] { ("abe", (Uri?)null), ("bob", (Uri?)null), ("b", (Uri?)null) }, Week1, CancellationToken.None);
        await snapshots.WritePlacements(snapshotId,
            players.Select((p, i) => new PlacementRow(board.Id, p.Id, i + 1, 990000 - i)).ToArray(),
            CancellationToken.None);
        await snapshots.Seal(snapshotId, Week1.AddMinutes(41), CancellationToken.None);

        var hits = await Snapshots().SearchPlayersInSnapshot(snapshotId, "b", 10, CancellationToken.None);

        Assert.Equal(new[] { "b", "bob", "abe" }, hits.Select(p => p.Username));
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-003")]
    [Trait("Verifies", "OPLAYER-004")]
    public async Task TagSearchExcludesATagThatLeftTheBoards()
    {
        var (snapshotId, _, _, _) = await SeedSealedSnapshot(Week1);
        await Snapshots().EnsurePlayers(MixEnum.Phoenix2, new[] { ("alistair", (Uri?)null) }, Week1,
            CancellationToken.None);

        var matched = await Snapshots()
            .SearchPlayersInSnapshot(snapshotId, "ali", 10, CancellationToken.None);

        Assert.Equal(new[] { "alice" }, matched.Select(p => p.Username));
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-003")]
    public async Task FilterNamesKeepsOnlyTheTagsThatPlacedInTheSnapshot()
    {
        var (snapshotId, _, _, _) = await SeedSealedSnapshot(Week1);
        await Snapshots().EnsurePlayers(MixEnum.Phoenix2, new[] { ("departed", (Uri?)null) }, Week1,
            CancellationToken.None);

        var current = await Snapshots().FilterNamesInSnapshot(snapshotId,
            new[] { "alice", "departed", "never-existed" }, CancellationToken.None);

        Assert.Equal(new[] { "alice" }, current);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-004")]
    public async Task TagSearchAsksTheDatabaseForNothingWhenThereIsNothingToAskFor()
    {
        var (snapshotId, _, _, _) = await SeedSealedSnapshot(Week1);

        Assert.Empty(await Snapshots().SearchPlayersInSnapshot(snapshotId, "  ", 10,
            CancellationToken.None));
        Assert.Empty(await Snapshots().SearchPlayersInSnapshot(snapshotId, "alice", 0,
            CancellationToken.None));
        Assert.Empty(await Snapshots().FilterNamesInSnapshot(snapshotId, Array.Empty<string>(),
            CancellationToken.None));
    }

    [Fact]
    public async Task PlayersByUserIdsReadTheLinkedRowsOfOneMixAndNothingElse()
    {
        var identity = Identity();
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        await identity.LinkPlayer(MixEnum.Phoenix2, "alice", alice, Week1, CancellationToken.None);
        await identity.LinkPlayer(MixEnum.Phoenix2, "bob", bob, Week1, CancellationToken.None);
        await identity.LinkPlayer(MixEnum.Phoenix, "alice-on-phoenix", alice, Week1, CancellationToken.None);

        var players = await Snapshots().GetPlayersByUserIds(MixEnum.Phoenix2, new[] { alice, bob, stranger },
            CancellationToken.None);

        Assert.Equal(2, players.Count);
        Assert.Equal("alice", players.Single(p => p.UserId == alice).Username);
        Assert.Equal("bob", players.Single(p => p.UserId == bob).Username);
        Assert.Empty(await Snapshots().GetPlayersByUserIds(MixEnum.Phoenix2, Array.Empty<Guid>(),
            CancellationToken.None));
        Assert.Equal("alice", (await Snapshots().GetPlayerByUserId(MixEnum.Phoenix2, alice, CancellationToken.None))!.Username);
        Assert.Null(await Snapshots().GetPlayerByUserId(MixEnum.Phoenix2, stranger, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    [Trait("Verifies", "ADMIN-023")]
    public async Task TheRunsThatNeverFinishedComeWithEachMixesNewestFinishedOne()
    {
        var snapshots = Snapshots();
        await SeedSealedSnapshot(Week1);
        var newest = await SeedSealedSnapshot(Week2);
        var broken = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week2.AddDays(7), CancellationToken.None);
        var only = await snapshots.CreateRun(MixEnum.Phoenix, false, Week1, CancellationToken.None);

        var runs = await snapshots.GetUnfinishedAndLatestRuns(CancellationToken.None);

        Assert.Equal([(MixEnum.Phoenix2, newest.snapshotId, true), (MixEnum.Phoenix2, broken, false), (MixEnum.Phoenix, only, false)],
            runs.OrderBy(run => run.Run.Id).Select(run => (run.Mix, run.Run.Id, run.Run.CompletedAt != null)));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    public async Task OnlyAProposalWithANewTagThatNobodyAnsweredWaits()
    {
        var identity = Identity();
        await identity.WriteFindings(MixEnum.Phoenix2, [Finding(), Finding(newPlayerId: null) with { OldPlayerId = 12 }, Finding(newPlayerId: 23) with { OldPlayerId = 13 }], CancellationToken.None);
        var answered = (await identity.GetFindings(MixEnum.Phoenix2, true, CancellationToken.None)).Single(finding => finding.OldPlayerId == 13);
        await identity.SetProposalStatus(answered.Id, ProposalStatuses.AutoAccepted, CancellationToken.None);
        await Snapshots().UpsertMissingCharts(MixEnum.Phoenix2, [new MissingChartSighting("Mystery Song", "Double", 27), new MissingChartSighting("Other Song", "Single", 24)], Week1, CancellationToken.None);

        Assert.Equal(new WaitingOnTheBoards(1, 2, 0, 0), await Snapshots().CountWhatWaits(new DateOnly(2026, 12, 24), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task TodaysImportsAreCountedAndTheOnesThatFailedOnPiuGame()
    {
        var (imports, midnight) = (new EFImportResultRepository(_fixture.DbContextFactory), new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero));
        foreach (var (at, outcome) in new[] { (midnight, ImportOutcome.PiuGameError), (midnight.AddHours(5), ImportOutcome.Completed), (midnight.AddHours(6), ImportOutcome.CredentialRejected), (midnight.AddSeconds(-1), ImportOutcome.PiuGameError) })
            await imports.Close(await imports.Open(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, null, at.AddMinutes(-1)), at, outcome, 0);
        await imports.Open(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, null, midnight.AddHours(7));

        Assert.Equal(new WaitingOnTheBoards(0, 0, 3, 1), await Snapshots().CountWhatWaits(new DateOnly(2026, 12, 24), CancellationToken.None));
    }
}
