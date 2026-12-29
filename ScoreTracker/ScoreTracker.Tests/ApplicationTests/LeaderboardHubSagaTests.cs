using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LeaderboardHubSagaTests
{
    private static readonly DateTimeOffset Week2 = new(2026, 7, 12, 17, 11, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Week1 = Week2.AddDays(-7);
    private static readonly Guid ChartA = Guid.NewGuid();
    private static readonly Guid ChartB = Guid.NewGuid();

    private static SnapshotRun Run(int id, DateTimeOffset at, bool baseline = false)
    {
        return new SnapshotRun(id, at.AddMinutes(-40), at, baseline, "Sealed", 600, 600, 0, null);
    }

    private sealed record Fixture(Mock<IOfficialSnapshotRepository> Snapshots,
        Mock<IOfficialRecordRepository> Records, LeaderboardHubSaga Saga);

    private static Fixture Arrange(SnapshotRun? latest, SnapshotRun? previous = null)
    {
        var snapshots = new Mock<IOfficialSnapshotRepository>();
        snapshots.Setup(s => s.GetLatestSealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(latest);
        snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(previous);
        snapshots.Setup(s => s.GetPlacementDetails(It.IsAny<int>(), It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlacementDetail>());
        snapshots.Setup(s => s.GetPlayersByIds(It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
                ids.Select(id => new PlayerDimension(id, $"PLAYER{id}",
                    new Uri($"https://example.invalid/{id}.png"), null)).ToArray());
        snapshots.Setup(s => s.GetUnfinishedRuns(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SnapshotRun>());
        var records = new Mock<IOfficialRecordRepository>();
        records.Setup(r => r.GetHighlights(It.IsAny<int>(), false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HighlightRow>());
        var saga = new LeaderboardHubSaga(snapshots.Object, records.Object,
            new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Week2.AddDays(3)).Object);
        return new Fixture(snapshots, records, saga);
    }

    private static PlacementDetail Chart(int playerId, Guid chartId, int place, decimal score, int level = 24,
        string type = "Single", int boardId = 0)
    {
        return new PlacementDetail(playerId, boardId == 0 ? chartId.GetHashCode() & 0xFFFF : boardId,
            LeaderboardTypes.Chart, $"Board {chartId}", chartId, type, level, place, score);
    }

    private static PlacementDetail Pumbility(int playerId, int place, decimal value, string board = "PUMBILITY")
    {
        return new PlacementDetail(playerId, 900 + board.Length, LeaderboardTypes.Rating, board, null, null,
            null, place, value);
    }

    private static PlacementDetail[] PumbilityBoard(int places, decimal above, string board = "PUMBILITY")
    {
        return Enumerable.Range(1, places)
            .Select(place => Pumbility(place, place, above - place, board))
            .ToArray();
    }

    private static void WithWeek(Fixture f, int snapshotId, params PlacementDetail[][] boards)
    {
        f.Snapshots.Setup(s => s.GetPlacementDetails(snapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(boards.SelectMany(b => b).ToArray());
    }

    private static PlacementDetail[] BoardOf(string type, params int[] playersBestFirst)
    {
        return type == "CoOp"
            ? playersBestFirst
                .SelectMany((player, better) => Enumerable.Range(better, playersBestFirst.Length - better)
                    .Select(_ => CoOpChart(player, Guid.NewGuid(), 1, 1_000_000)))
                .ToArray()
            : playersBestFirst
                .Select((player, better) => Pumbility(player, better + 1, 19000m - better))
                .ToArray();
    }

    private static void WithEntryBars(Fixture f, MixEnum mix, string board, int depth,
        params (int SnapshotId, DateTimeOffset At, decimal Value, int Rows)[] weeks)
    {
        f.Snapshots.Setup(s => s.GetBoardFloorHistory(mix, board, depth, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(weeks);
    }

    private static PlacementDetail CoOpChart(int playerId, Guid chartId, int place, decimal score)
    {
        return new PlacementDetail(playerId, chartId.GetHashCode() & 0xFFFF, LeaderboardTypes.Chart,
            $"Board {chartId}", chartId, "CoOp", null, place, score);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-005")]
    public async Task ChartBoardServesTheLatestSealedBoardInPlaceOrder()
    {
        var fixture = Arrange(Run(4, Week2));
        fixture.Snapshots.Setup(s => s.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(516, LeaderboardTypes.Chart, "1948 D29", ChartA, "Double", 29),
                new BoardDimension(9, LeaderboardTypes.Rating, "PUMBILITY", null, null, null)
            });
        fixture.Snapshots.Setup(s => s.GetBoardPlacements(4, 516, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlacementRow(516, 7, 2, 951210),
                new PlacementRow(516, 3, 1, 962777)
            });

        var board = await fixture.Saga.Handle(new GetOfficialChartBoardQuery(MixEnum.Phoenix2, ChartA),
            CancellationToken.None);

        Assert.NotNull(board);
        Assert.Equal(new[] { 1, 2 }, board!.Entries.Select(e => e.Place).ToArray());
        Assert.Equal("PLAYER3", board.Entries[0].Player.Username);
        Assert.Equal(962777, board.Entries[0].Score);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-005")]
    public async Task ChartBoardIsNullWhenTheChartHasNoBoard()
    {
        var fixture = Arrange(Run(4, Week2));
        fixture.Snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BoardDimension>());

        Assert.Null(await fixture.Saga.Handle(new GetOfficialChartBoardQuery(MixEnum.Phoenix2, ChartA),
            CancellationToken.None));
    }

    [Fact]
    public async Task LinkedTagResolvesThroughThePlayerDimension()
    {
        var fixture = Arrange(Run(4, Week2));
        var userId = Guid.NewGuid();
        fixture.Snapshots.Setup(s => s.GetPlayerByUserId(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerDimension(3, "FEFEMZ#1489", null, userId));

        Assert.Equal("FEFEMZ#1489", await fixture.Saga.Handle(
            new GetLinkedOfficialPlayerTagQuery(MixEnum.Phoenix2, userId), CancellationToken.None));
        Assert.Null(await fixture.Saga.Handle(
            new GetLinkedOfficialPlayerTagQuery(MixEnum.Phoenix2, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-004")]
    public async Task HighlightsAreNullBeforeTheFirstSeal()
    {
        var f = Arrange(latest: null);

        Assert.Null(await f.Saga.Handle(new GetWeeklyHighlightsQuery(MixEnum.Phoenix2),
            CancellationToken.None));
    }

    [Fact]
    public async Task HighlightsGroupByKindAndResolvePlayers()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        f.Records.Setup(r => r.GetHighlights(2, false, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new HighlightRow(HighlightKinds.PumbilityMover, 1, 11, null, 900, null, null, null, null,
                18204.51m, 31, 17),
            new HighlightRow(HighlightKinds.FolderGradeFirst, 1, 12, null, 10, ChartA, "Double", 26, "PG",
                1_000_000, 998000, null),
            new HighlightRow(HighlightKinds.ChartGradeFirst, 1, 13, null, 11, ChartB, "Single", 24, "SSS",
                991000, 989000, null),
            new HighlightRow(HighlightKinds.NewNumberOne, 1, 14, 15, 12, ChartB, "Single", 25, null,
                997342, 995000, null),
            new HighlightRow(HighlightKinds.BoardsClimbed, 1, 16, null, null, null, null, null, null, null,
                388, 21)
        });

        var result = await f.Saga.Handle(new GetWeeklyHighlightsQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(Week2, result!.SnapshotAt);
        Assert.Equal(Week1, result.PreviousSnapshotAt);
        var mover = Assert.Single(result.Movers);
        Assert.Equal("PLAYER11", mover.Player.Username);
        Assert.Equal(31, mover.PreviousRank);
        Assert.Equal(17, mover.NewRank);
        Assert.Equal(2, result.WorldFirsts.Count);
        Assert.True(result.WorldFirsts[0].IsFolderFirst);
        Assert.Equal("PG", result.WorldFirsts[0].GradeBand);
        var numberOne = Assert.Single(result.NewNumberOnes);
        Assert.Equal("PLAYER15", numberOne.Dethroned!.Username);
        var climbed = Assert.Single(result.BoardsClimbed);
        Assert.Equal(21, climbed.BoardsClimbed);
        Assert.Equal(388, climbed.NetPlacesGained);
    }

    [Fact]
    public async Task VisitorsWhoArriveTogetherShareOneReadOfTheBoards()
    {
        var f = Arrange(Run(2, Week2));
        var boards = SlowBoards(f);

        var visitors = Enumerable.Range(0, 12)
            .Select(_ => f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2), CancellationToken.None))
            .ToArray();
        boards.SetResult(new[] { Pumbility(1, 1, 30000m) });
        var answers = await Task.WhenAll(visitors);

        Assert.All(answers, a => Assert.Equal(1, Assert.Single(a.Rankings).Rank));
        f.Snapshots.Verify(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AVisitorWhoLeavesDoesNotTakeTheBoardsFromThoseStillWaiting()
    {
        var f = Arrange(Run(2, Week2));
        var boards = SlowBoards(f);
        using var leaving = new CancellationTokenSource();

        var first = f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2), leaving.Token);
        var second = f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2), CancellationToken.None);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        boards.SetResult(new[] { Pumbility(1, 1, 30000m) });

        Assert.Single((await second).Rankings);
        f.Snapshots.Verify(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AFailedReadOfTheBoardsIsTriedAgainByTheNextVisitor()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.SetupSequence(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException())
            .ReturnsAsync(new[] { Pumbility(1, 1, 30000m) });

        await Assert.ThrowsAsync<TimeoutException>(() =>
            f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2), CancellationToken.None));
        var next = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Single(next.Rankings);
    }

    private static TaskCompletionSource<IReadOnlyList<PlacementDetail>> SlowBoards(Fixture f)
    {
        var boards = new TaskCompletionSource<IReadOnlyList<PlacementDetail>>();
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .Returns((int _, PlacementScope _, CancellationToken ct) => boards.Task.WaitAsync(ct));
        return boards;
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-001")]
    [Trait("Verifies", "RANKINGS-003")]
    [Trait("Verifies", "RANKINGS-004")]
    public async Task Phoenix2RankingsFollowTheOfficialBoardWithDeltas()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Pumbility(11, 1, 19412.88m),
            Pumbility(12, 2, 19205.13m),
            Chart(11, ChartA, 1, 997000, level: 26, type: "Double", boardId: 500),
            Chart(11, ChartB, 2, 993000, level: 24, boardId: 501),
            Chart(12, ChartB, 1, 995000, level: 24, boardId: 501)
        });
        f.Snapshots.Setup(s => s.GetPlacementDetails(1, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Pumbility(11, 2, 19100.00m),
            Pumbility(12, 1, 19180.00m)
        });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.True(result.RatingIsOfficial);
        Assert.Equal(2, result.Rankings.Count);
        var top = result.Rankings[0];
        Assert.Equal(1, top.Rank);
        Assert.Equal(2, top.PreviousRank);
        Assert.Equal("PLAYER11", top.Player.Username);
        Assert.Equal(19412.88m, top.Rating);
        Assert.Equal(2, top.BoardsInTop);
    }

    [Theory]
    [InlineData("All")]
    [InlineData("CoOp")]
    [Trait("Verifies", "RANKINGS-004")]
    [Trait("Verifies", "RANKINGS-005")]
    public async Task ANewcomerHasAnEarlierPlaceOnlyAboveWhereLastWeeksBoardEnded(string type)
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        WithWeek(f, 1, BoardOf(type, 1, 2, 3, 4));
        WithWeek(f, 2, BoardOf(type, 1, 11, 2, 12, 13, 4, 14));

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2, type),
            CancellationToken.None);

        Assert.Equal(new (string, int, int?)[]
        {
            ("PLAYER1", 1, 1), ("PLAYER11", 2, 5), ("PLAYER2", 3, 2), ("PLAYER12", 4, 5), ("PLAYER13", 5, null),
            ("PLAYER4", 6, 4), ("PLAYER14", 7, null)
        }, result.Rankings.Select(r => (r.Player.Username, r.Rank, r.PreviousRank)));
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(5, null)]
    [InlineData(6, null)]
    [Trait("Verifies", "OPLAYER-008")]
    public async Task AProfileOfANewcomerShowsAClimbOrNoChangeAndNeverAFall(int place, int? change)
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        WithWeek(f, 1, BoardOf("All", 1, 2, 3, 4));
        f.Snapshots.Setup(s => s.GetPlayerByUsername(MixEnum.Phoenix2, "NIMBUS9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerDimension(11, "NIMBUS9", null, null));
        f.Snapshots.Setup(s => s.GetPlayerTimeline(11, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerTimelineRow(2, Week2, LeaderboardTypes.Rating, "PUMBILITY", null, place, 15000m)
            });

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        Assert.Equal(place, profile!.PumbilityRank);
        Assert.Equal(change, profile.PumbilityRankDelta);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-003")]
    public async Task AMixWithNoMirroredPumbilityBoardRanksNobody()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Chart(11, ChartA, 1, 995000, level: 24, boardId: 500),
            Chart(12, ChartA, 2, 970000, level: 24, boardId: 500)
        });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Empty(result.Rankings);
        Assert.True(result.RatingIsOfficial);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-005")]
    public async Task CoOpRankingsComputeFromCoOpBoardsWithInferredPlates()
    {
        var f = Arrange(Run(2, Week2));
        var coopA = Guid.NewGuid();
        var coopB = Guid.NewGuid();
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            CoOpChart(11, coopA, 1, 1_000_000),
            CoOpChart(11, coopB, 2, 995_000),
            CoOpChart(12, coopA, 2, 994_999),
            Chart(12, ChartA, 1, 999_000, level: 26, boardId: 500)
        });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2, "CoOp"),
            CancellationToken.None);

        Assert.False(result.RatingIsOfficial);
        Assert.Equal(2, result.Rankings.Count);
        var top = result.Rankings[0];
        Assert.Equal("PLAYER11", top.Player.Username);
        Assert.Equal(121.60m + 121.28m, top.Rating, 2);
        Assert.Equal(2, top.BoardsInTop);
        var second = result.Rankings[1];
        Assert.Equal(119.84m, second.Rating, 2);
        Assert.Equal(1, second.BoardsInTop);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-005")]
    public async Task CoOpRankingsSumEveryMirroredChartWithNoTopFiftyCut()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 60).Select(_ => CoOpChart(11, Guid.NewGuid(), 1, 1_000_000)).ToArray());

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2, "CoOp"),
            CancellationToken.None);

        var top = Assert.Single(result.Rankings);
        Assert.Equal(60 * 121.60m, top.Rating, 2);
        Assert.Equal(60, top.BoardsInTop);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public async Task StandardRankingsNeverCountCoOpBoards()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Pumbility(11, 1, 17_900m),
            Chart(11, ChartA, 1, 995_000, level: 24, boardId: 500),
            CoOpChart(12, Guid.NewGuid(), 1, 1_000_000)
        });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix),
            CancellationToken.None);

        var only = Assert.Single(result.Rankings);
        Assert.Equal("PLAYER11", only.Player.Username);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    public async Task ProfileBuildsTilesHistoryAndPlacementDeltas()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        var player = new PlayerDimension(11, "NIMBUS9", null, null);
        f.Snapshots.Setup(s => s.GetPlayerByUsername(MixEnum.Phoenix2, "NIMBUS9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(player);
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Chart(11, ChartA, 1, 999120, level: 24, type: "Double", boardId: 500)
        });
        f.Snapshots.Setup(s => s.GetPlayerTimeline(11, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new PlayerTimelineRow(1, Week1, LeaderboardTypes.Rating, "PUMBILITY", null, 9, 17755.00m),
            new PlayerTimelineRow(1, Week1, LeaderboardTypes.Chart, "Altale D24", ChartA, 3, 998000),
            new PlayerTimelineRow(2, Week2, LeaderboardTypes.Rating, "PUMBILITY", null, 8, 17903.40m),
            new PlayerTimelineRow(2, Week2, LeaderboardTypes.Chart, "Altale D24", ChartA, 1, 999120)
        });

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Equal(17903.40m, profile!.Pumbility);
        Assert.Equal(8, profile.PumbilityRank);
        Assert.Equal(1, profile.PumbilityRankDelta);
        Assert.Equal(1, profile.BoardsInTop);
        Assert.Equal(1, profile.NumberOnes);
        Assert.Equal(2, profile.History.Count);
        Assert.Equal(17755.00m, profile.History[0].Pumbility);
        var placement = Assert.Single(profile.Placements);
        Assert.Equal(2, placement.PlaceDelta);
        Assert.True(placement.ComputedRating > 0);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    public async Task AProfileListsMirroredBoardRowsOnlyEvenForALinkedAccount()
    {
        var f = Arrange(Run(2, Week2));
        var boardChart = new ChartBuilder().WithLevel(24).WithType(ChartType.Single).Build();
        f.Snapshots.Setup(s => s.GetPlayerByUsername(MixEnum.Phoenix2, "NIMBUS9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerDimension(11, "NIMBUS9", null, Guid.NewGuid()));
        f.Snapshots.Setup(s => s.GetPlayerTimeline(11, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new PlayerTimelineRow(2, Week2, LeaderboardTypes.Chart, "Board", boardChart.Id, 3, 991000)
        });

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        Assert.NotNull(profile);
        var placement = Assert.Single(profile!.Placements);
        Assert.Equal(boardChart.Id, placement.ChartId);
        Assert.Equal(3, placement.Place);
        Assert.Equal(1, profile.BoardsInTop);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-005")]
    public async Task PopularityCarriesPreviousPlaceAndTrend()
    {
        var f = Arrange(Run(3, Week2));
        f.Snapshots.Setup(s => s.GetPopularityHistory(MixEnum.Phoenix2, 8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (3, ChartA, 1), (3, ChartB, 2),
                (2, ChartA, 3), (2, ChartB, 1),
                (1, ChartA, 4)
            });

        var result = await f.Saga.Handle(new GetOfficialPopularityQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal(ChartA, result[0].ChartId);
        Assert.Equal(3, result[0].PreviousPlace);
        Assert.Equal(new[] { 4, 3, 1 }, result[0].RecentPlaces);
        Assert.Equal(new[] { 1, 2 }, result[1].RecentPlaces);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    [Trait("Verifies", "RANKINGS-014")]
    public async Task WhatItTakesBuildsTheLadderFromAFullBoard()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        WithWeek(f, 1, PumbilityBoard(7000, 19900m));
        WithWeek(f, 2, PumbilityBoard(7000, 20000m));
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY", 7000, (1, Week1, 12900m, 7000), (2, Week2, 13000m, 7000));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.True(result.BoardFull);
        Assert.Equal(7000, result.BoardCount);
        Assert.NotNull(result.Entry);
        Assert.Equal(7000, result.Entry!.Rank);
        Assert.Equal(13000m, result.Entry.Value);
        Assert.Equal(100m, result.Entry.WeekDelta);
        Assert.NotNull(result.Entry.LevelForAAA);
        Assert.True(result.Entry.LevelForSSS <= result.Entry.LevelForAAA);
        Assert.Equal(34, result.Tiers.Count);
        Assert.Equal(7000, result.Tiers[0].Rank);
        Assert.Equal(1, result.Tiers[^1].Rank);
        Assert.Equal(2, result.History.Count);
        Assert.Equal(new[] { "All" }, result.Boards.Select(b => b.Type).ToArray());
        Assert.Equal(13000m, result.Boards.Single(b => b.Type == "All").EntryValue);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    [Trait("Verifies", "RANKINGS-014")]
    [Trait("Verifies", "RANKINGS-015")]
    public async Task WhatItTakesOnPhoenixStillStopsAtTheThousandthPlace()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        WithWeek(f, 1, PumbilityBoard(1000, 62000m));
        WithWeek(f, 2, PumbilityBoard(1000, 62100m));
        WithEntryBars(f, MixEnum.Phoenix, "PUMBILITY", 1000, (1, Week1, 61000m, 1000), (2, Week2, 61100m, 1000));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.True(result.BoardFull);
        Assert.Equal(1000, result.Entry!.Rank);
        Assert.Equal(61100m, result.Entry.Value);
        Assert.Equal(100m, result.Entry.WeekDelta);
        Assert.Equal(28, result.Tiers.Count);
        Assert.Equal(1000, result.Tiers[0].Rank);
        Assert.Equal(61100m, Assert.Single(result.Boards).EntryValue);
        Assert.Equal(new[] { 61000m, 61100m }, result.History.Select(h => h.Value));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-015")]
    public async Task TheEntryBarOverTimeLeavesOutTheWeeksBeforeTheRankingGotDeeper()
    {
        var week3 = Week2.AddDays(7);
        var f = Arrange(Run(3, week3), Run(2, Week2));
        WithWeek(f, 2, PumbilityBoard(7000, 19900m));
        WithWeek(f, 3, PumbilityBoard(7000, 20000m));
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY", 7000, (1, Week1, 17500m, 1000), (2, Week2, 12900m, 7000),
            (3, week3, 13000m, 7000));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(new[] { (Week2, 12900m), (week3, 13000m) }, result.History.Select(h => (h.At, h.Value)));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    [Trait("Verifies", "RANKINGS-014")]
    public async Task TheWeekTheRankingGotDeeperHasAChangeOnlyWhereTheWeekBeforeReached()
    {
        var f = Arrange(Run(2, Week2), Run(1, Week1));
        WithWeek(f, 1, PumbilityBoard(1000, 19900m));
        WithWeek(f, 2, PumbilityBoard(7000, 20000m));
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY", 7000, (1, Week1, 18900m, 1000), (2, Week2, 13000m, 7000));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(13000m, result.Entry!.Value);
        Assert.Null(result.Entry.WeekDelta);
        Assert.Null(Assert.Single(result.Boards).WeekDelta);
        Assert.Equal(100m, result.Tiers.Single(t => t.Rank == 1000).WeekDelta);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-014")]
    public async Task AMixWithoutAnOfficialRankingHasNoCutlines()
    {
        var f = Arrange(Run(2, Week2));
        WithWeek(f, 2, PumbilityBoard(7000, 20000m));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Rise), CancellationToken.None);

        Assert.False(result.BoardFull);
        Assert.Null(result.Entry);
        Assert.Empty(result.Tiers);
        Assert.Empty(result.History);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-012")]
    public async Task WhatItTakesOnlyComparesBoardsTheMixPublishes()
    {
        var f = Arrange(Run(2, Week2));
        WithWeek(f, 2, PumbilityBoard(7000, 20000m), PumbilityBoard(7000, 18000m, "PUMBILITY Singles"));
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY", 7000);

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(new[] { "All", "Singles" }, result.Boards.Select(b => b.Type).ToArray());
        Assert.Equal(11000m, result.Boards.Single(b => b.Type == "Singles").EntryValue);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-014")]
    public async Task ABoardShortOfTheMixesLastPlaceIsNotFull()
    {
        var f = Arrange(Run(2, Week2));
        WithWeek(f, 2, PumbilityBoard(7000, 20000m), PumbilityBoard(5480, 18000m, "PUMBILITY Singles"));
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY Singles", 7000, (2, Week2, 12520m, 5480));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2, "Singles"),
            CancellationToken.None);

        Assert.False(result.BoardFull);
        Assert.Equal(5480, result.BoardCount);
        Assert.Null(result.Entry);
        Assert.Equal(5000, result.Tiers[0].Rank);
        Assert.Empty(result.History);
        Assert.Equal(new[] { ("All", true, (decimal?)13000m), ("Singles", false, null) },
            result.Boards.Select(b => (b.Type, b.BoardFull, b.EntryValue)));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-014")]
    [Trait("Verifies", "RANKINGS-016")]
    public async Task WhatItTakesOnAnUnfullBoardHasNoEntryButStillLaddersWhatExists()
    {
        var f = Arrange(Run(2, Week2));
        var partialBoard = Enumerable.Range(1, 250)
            .Select(rank => Pumbility(rank, rank, 18000m - rank * 10))
            .ToArray();
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(partialBoard);
        WithEntryBars(f, MixEnum.Phoenix2, "PUMBILITY", 7000, (2, Week2, 15500m, 250));

        var result = await f.Saga.Handle(new GetWhatItTakesQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.False(result.BoardFull);
        Assert.Equal(250, result.BoardCount);
        Assert.Null(result.Entry);
        Assert.Contains(result.Tiers, t => t.Rank == 200);
        Assert.DoesNotContain(result.Tiers, t => t.Rank == 300);
        Assert.Empty(result.History);
    }

    [Fact]
    public async Task ImportRunsProjectTheRunState()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetRecentRuns(MixEnum.Phoenix2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Run(2, Week2),
                new SnapshotRun(1, Week1.AddMinutes(-18), null, false, "ChartBoards", 609, 214, 2,
                    "HTTP 503 from piugame.com")
            });

        var runs = await f.Saga.Handle(new GetImportRunsQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(2, runs.Count);
        Assert.Null(runs[1].CompletedAt);
        Assert.Equal("ChartBoards", runs[1].Stage);
        Assert.Contains("503", runs[1].Error);
        Assert.DoesNotContain(runs, r => r.CanFinish);
    }

    [Fact]
    public async Task ImportRunsMarkOnlyTheRunToFinishNext()
    {
        var f = Arrange(Run(26, Week1));
        var sunday = new SnapshotRun(27, Week2.AddMinutes(-40), null, false, "Highlights", 0, 0, 0,
            "Execution Timeout Expired", Week2.AddMinutes(17));
        var tuesday = new SnapshotRun(28, Week2.AddDays(2), null, false, "Highlights", 0, 0, 0,
            "Execution Timeout Expired", Week2.AddDays(2).AddMinutes(57));
        f.Snapshots.Setup(s => s.GetUnfinishedRuns(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { sunday, tuesday });
        f.Snapshots.Setup(s => s.GetRecentRuns(MixEnum.Phoenix2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { tuesday, sunday, Run(26, Week1) });

        var runs = await f.Saga.Handle(new GetImportRunsQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(new[] { false, true, false }, runs.Select(r => r.CanFinish));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-007")]
    [Trait("Verifies", "SUPPL-004")]
    public async Task SupplementedRankingRowsCarryTheMarkAndOfficialRowsDoNot()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, PlacementScope.IncludingSupplemented,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Pumbility(11, 1, 19412.88m),
                Pumbility(12, 2, 19205.13m) with { IsSupplemented = true },
                Chart(11, ChartA, 1, 997000, level: 24, boardId: 500),
                Chart(12, ChartA, 301, 951000, level: 24, boardId: 500) with { IsSupplemented = true }
            });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2, Supplemented: true),
            CancellationToken.None);

        Assert.Equal(2, result.Rankings.Count);
        Assert.False(result.Rankings[0].Player.IsSupplemented);
        Assert.Equal("PLAYER11", result.Rankings[0].Player.Username);
        Assert.True(result.Rankings[1].Player.IsSupplemented);
        Assert.Equal("PLAYER12", result.Rankings[1].Player.Username);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    [Trait("Verifies", "SUPPL-012")]
    public async Task ProfileSaysWhenItsPumbilityCameFromTheSupplementedRow()
    {
        var f = Arrange(Run(2, Week2));
        var player = new PlayerDimension(12, "NEWCOMER", null, null);
        f.Snapshots.Setup(s => s.GetPlayerByUsername(MixEnum.Phoenix2, "NEWCOMER", It.IsAny<CancellationToken>()))
            .ReturnsAsync(player);
        f.Snapshots.Setup(s => s.GetPlayerTimeline(12, PlacementScope.IncludingSupplemented,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerTimelineRow(2, Week2, LeaderboardTypes.Rating, "PUMBILITY", null, 1432, 14320.50m,
                    IsSupplemented: true),
                new PlayerTimelineRow(2, Week2, LeaderboardTypes.Chart, "Altale D24", ChartA, 1, 999120)
            });

        var supplemented = await f.Saga.Handle(
            new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NEWCOMER", Supplemented: true),
            CancellationToken.None);

        Assert.NotNull(supplemented);
        Assert.Equal(14320.50m, supplemented!.Pumbility);
        Assert.True(supplemented.PumbilityIsSupplemented);
        Assert.False(supplemented.Player.IsSupplemented);

        f.Snapshots.Setup(s => s.GetPlayerTimeline(12, PlacementScope.OfficialOnly, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerTimelineRow(2, Week2, LeaderboardTypes.Chart, "Altale D24", ChartA, 1, 999120)
            });

        var official = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NEWCOMER"),
            CancellationToken.None);

        Assert.Null(official!.Pumbility);
        Assert.False(official.PumbilityIsSupplemented);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-007")]
    [Trait("Verifies", "SUPPL-004")]
    public async Task SupplementedCoOpRankingMarksAPlayerByTheirCoOpRowsOnly()
    {
        var f = Arrange(Run(2, Week2));
        var coopA = Guid.NewGuid();
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, PlacementScope.IncludingSupplemented,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                CoOpChart(11, coopA, 1, 1_000_000),
                Chart(12, ChartA, 1, 999_000, level: 26, boardId: 500),
                CoOpChart(12, coopA, 2, 994_999) with { IsSupplemented = true }
            });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix2, "CoOp", Supplemented: true),
            CancellationToken.None);

        Assert.Equal(2, result.Rankings.Count);
        Assert.False(result.Rankings.Single(r => r.Player.Username == "PLAYER11").Player.IsSupplemented);
        Assert.True(result.Rankings.Single(r => r.Player.Username == "PLAYER12").Player.IsSupplemented);
    }

    [Fact]
    public async Task LinkedTagsByIdsAnswerOneTagPerAccountAndSkipTheUnlinked()
    {
        var f = Arrange(Run(2, Week2));
        var linked = Guid.NewGuid();
        var renamed = Guid.NewGuid();
        var unlinked = Guid.NewGuid();
        f.Snapshots.Setup(s => s.GetPlayersByUserIds(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerDimension(11, "NIMBUS9", null, linked, Week2),
                new PlayerDimension(12, "OLDTAG#1", null, renamed, Week1),
                new PlayerDimension(13, "NEWTAG#1", null, renamed, Week2)
            });

        var tags = await f.Saga.Handle(
            new GetLinkedOfficialPlayerTagsQuery(MixEnum.Phoenix2, new[] { linked, renamed, unlinked }),
            CancellationToken.None);

        Assert.Equal(2, tags.Count);
        Assert.Equal("NIMBUS9", tags[linked]);
        Assert.Equal("NEWTAG#1", tags[renamed]);
        Assert.False(tags.ContainsKey(unlinked));
    }

    private static Fixture ArrangeProfile(MixEnum mix, IReadOnlyList<PlacementDetail> details,
        params PlayerTimelineRow[] currentRows)
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlayerByUsername(mix, "NIMBUS9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerDimension(11, "NIMBUS9", null, null));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(details);
        f.Snapshots.Setup(s => s.GetPlayerTimeline(11, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentRows);
        return f;
    }

    private static PlayerTimelineRow ChartRow(Guid chartId, int place, decimal score) =>
        new(2, Week2, LeaderboardTypes.Chart, $"Board {chartId}", chartId, place, score);

    private static PlayerTimelineRow PoolRow(string board, decimal value) =>
        new(2, Week2, LeaderboardTypes.Rating, board, null, 1, value);

    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public async Task AProfilePricesEachMirroredChartByItsOwnTypeAndInferredPlate()
    {
        var f = ArrangeProfile(MixEnum.Phoenix2, new[]
            {
                Chart(11, ChartA, 1, 990_000, level: 24, type: "Single", boardId: 500),
                Chart(11, ChartB, 1, 990_000, level: 24, type: "Double", boardId: 501)
            },
            ChartRow(ChartA, 1, 990_000), ChartRow(ChartB, 1, 990_000));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        Assert.Equal(260 * 1.496, profile!.Placements.Single(p => p.ChartId == ChartA).ComputedRating, 6);
        Assert.Equal(250 * 1.496, profile.Placements.Single(p => p.ChartId == ChartB).ComputedRating, 6);
    }

    [Fact]
    public async Task PhoenixPricesASingleAndADoubleAtTheSameLevelAlike()
    {
        var f = ArrangeProfile(MixEnum.Phoenix, new[]
            {
                Chart(11, ChartA, 1, 990_000, level: 24, type: "Single", boardId: 500),
                Chart(11, ChartB, 1, 990_000, level: 24, type: "Double", boardId: 501)
            },
            ChartRow(ChartA, 1, 990_000), ChartRow(ChartB, 1, 990_000));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix, "NIMBUS9"),
            CancellationToken.None);

        var single = profile!.Placements.Single(p => p.ChartId == ChartA).ComputedRating;
        Assert.True(single > 0);
        Assert.Equal(single, profile.Placements.Single(p => p.ChartId == ChartB).ComputedRating, 6);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public async Task AChartRowWhoseTypeDoesNotParseIsSkippedAndTheProfileStillBuilds()
    {
        var f = ArrangeProfile(MixEnum.Phoenix2, new[]
            {
                Chart(11, ChartA, 1, 990_000, level: 24, type: "Double", boardId: 500),
                new PlacementDetail(11, 501, LeaderboardTypes.Chart, "Board", ChartB, null, 24, 1, 990_000)
            },
            ChartRow(ChartA, 1, 990_000), ChartRow(ChartB, 1, 990_000));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        Assert.NotNull(profile);
        Assert.True(profile!.Placements.Single(p => p.ChartId == ChartA).ComputedRating > 0);
        Assert.Equal(0d, profile.Placements.Single(p => p.ChartId == ChartB).ComputedRating);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    [Trait("Verifies", "RANKINGS-009")]
    public async Task AProfileSaysWhichPublishedPoolsTheChartBoardsAccountFor()
    {
        var f = ArrangeProfile(MixEnum.Phoenix2, new[]
            {
                Chart(11, ChartA, 1, 990_000, level: 24, type: "Double", boardId: 500),
                Pumbility(11, 1, 18_000m),
                Pumbility(11, 1, 380m, PumbilityBoards.Doubles),
                Pumbility(12, 1, 9_000m, PumbilityBoards.Singles)
            },
            ChartRow(ChartA, 1, 990_000), PoolRow(PumbilityBoards.Combined, 18_000m),
            PoolRow(PumbilityBoards.Doubles, 380m));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix2, "NIMBUS9"),
            CancellationToken.None);

        var pools = profile!.Pools!.ToDictionary(p => p.Type);
        Assert.Equal(new[] { "All", "Singles", "Doubles" }, profile.Pools!.Select(p => p.Type).ToArray());
        Assert.Equal(18_000m, pools["All"].Published);
        Assert.False(pools["All"].IsComplete);
        Assert.Null(pools["Singles"].Published);
        Assert.False(pools["Singles"].IsComplete);
        Assert.True(pools["Doubles"].IsComplete);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-008")]
    [Trait("Verifies", "RANKINGS-009")]
    public async Task AMixWithOneBoardHasOnePool()
    {
        var f = ArrangeProfile(MixEnum.Phoenix, new[]
            {
                Chart(11, ChartA, 1, 990_000, level: 24, type: "Double", boardId: 500),
                Pumbility(11, 1, 900m)
            },
            ChartRow(ChartA, 1, 990_000), PoolRow(PumbilityBoards.Combined, 900m));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix, "NIMBUS9"),
            CancellationToken.None);

        var only = Assert.Single(profile!.Pools!);
        Assert.Equal("All", only.Type);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public async Task APerformanceChartIsWorthNothingAndDoesNotFillThePool()
    {
        var singles = Enumerable.Range(0, 49).Select(_ => Guid.NewGuid()).ToArray();
        var performance = Guid.NewGuid();
        var f = ArrangeProfile(MixEnum.Phoenix,
            singles.Select((id, i) => Chart(11, id, 1, 990_000, type: "Single", boardId: 600 + i))
                .Append(Chart(11, performance, 1, 990_000, type: "SinglePerformance", boardId: 700))
                .ToArray(),
            ChartRow(performance, 1, 990_000));

        var profile = await f.Saga.Handle(new GetOfficialPlayerProfileQuery(MixEnum.Phoenix, "NIMBUS9"),
            CancellationToken.None);

        Assert.Equal(0d, profile!.Placements.Single(p => p.ChartId == performance).ComputedRating);
        Assert.False(Assert.Single(profile.Pools!).IsComplete);
    }

    [Fact]
    public async Task APerformanceChartStillCountsAmongTheBoardsARankedPlayerIsOn()
    {
        var f = Arrange(Run(2, Week2));
        f.Snapshots.Setup(s => s.GetPlacementDetails(2, It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Chart(11, ChartA, 1, 990_000, type: "Single", boardId: 500),
                Chart(11, ChartB, 1, 990_000, type: "SinglePerformance", boardId: 501),
                Pumbility(11, 1, 900m)
            });

        var result = await f.Saga.Handle(new GetOfficialRankingsQuery(MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Equal(2, Assert.Single(result.Rankings).BoardsInTop);
    }
}
