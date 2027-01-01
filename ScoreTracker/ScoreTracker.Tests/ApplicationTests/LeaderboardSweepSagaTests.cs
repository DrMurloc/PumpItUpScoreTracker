using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LeaderboardSweepSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 12, 16, 30, 0, TimeSpan.Zero);
    private const int SnapshotId = 77;
    private const int PreviousSnapshotId = 76;

    private sealed record Fixture(
        Mock<IOfficialSiteClient> Site,
        Mock<IOfficialSnapshotRepository> Snapshots,
        Mock<IOfficialRecordRepository> Records,
        Mock<ITierListRepository> TierLists,
        LeaderboardSweepSaga Saga)
    {
        public Mock<IChartRepository> Charts { get; init; } = null!;
        public Mock<IMediator> Mediator { get; init; } = null!;
        public Mock<IOfficialPlayerIdentityRepository> Identity { get; init; } = null!;
        public Mock<IBus> Bus { get; init; } = null!;
    }

    private static Fixture Arrange(
        IEnumerable<RatingBoardEntry>? ratingBoards = null,
        IEnumerable<OfficialChartBoardResult>? chartBoards = null,
        IEnumerable<ChartPopularityLeaderboardEntry>? popularity = null,
        bool hasSealed = true,
        bool unsealedInFlight = false)
    {
        var site = new Mock<IOfficialSiteClient>();
        site.Setup(s => s.GetRatingBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ratingBoards ?? Array.Empty<RatingBoardEntry>());
        site.Setup(s => s.GetOfficialChartBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .Returns(ToAsync(chartBoards ?? Array.Empty<OfficialChartBoardResult>()));
        site.Setup(s => s.GetOfficialChartLeaderboardEntries(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<ChartPopularityLeaderboardEntry>)(popularity ??
                    Array.Empty<ChartPopularityLeaderboardEntry>()).ToArray(),
                (IReadOnlyList<MissingChartSighting>)Array.Empty<MissingChartSighting>()));

        var snapshots = new Mock<IOfficialSnapshotRepository>();
        snapshots.Setup(s => s.AnySealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasSealed);
        snapshots.Setup(s => s.HasLiveRun(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(unsealedInFlight);
        snapshots.Setup(s => s.CreateRun(It.IsAny<MixEnum>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(SnapshotId);
        var boardIds = 0;
        snapshots.Setup(s => s.EnsureBoard(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, string type, string name, Guid? chartId, string? chartType, int? level,
                    CancellationToken _) =>
                new BoardDimension(++boardIds, type, name, chartId, chartType, level));
        var playerIds = 0;
        var knownPlayers = new Dictionary<string, PlayerDimension>(StringComparer.OrdinalIgnoreCase);
        snapshots.Setup(s => s.EnsurePlayers(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<(string Username, Uri? Avatar)>>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<(string Username, Uri? Avatar)> players,
                DateTimeOffset _, CancellationToken _) =>
            {
                foreach (var (username, avatar) in players)
                    if (knownPlayers.TryGetValue(username, out var existing))
                        knownPlayers[username] = existing with { Avatar = avatar ?? existing.Avatar };
                    else
                        knownPlayers[username] = new PlayerDimension(++playerIds, username, avatar, null);
                return (IReadOnlyList<PlayerDimension>)players
                    .Select(p => knownPlayers[p.Username]).ToArray();
            });

        snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BoardDimension>());
        snapshots.Setup(s => s.GetPlacements(It.IsAny<int>(), It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlacementRow>());
        snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>())).ReturnsAsync((SnapshotRun?)null);

        snapshots.Setup(s => s.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerDimension>());
        snapshots.Setup(s => s.GetSeenPlayerIds(It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<PlacementScope>(),
                It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int>());
        snapshots.Setup(s => s.GetUnfinishedRuns(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SnapshotRun>());

        var records = new Mock<IOfficialRecordRepository>();
        records.Setup(r => r.GetBoardRecords(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BoardRecordRow>());
        records.Setup(r => r.GetFolderRecords(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FolderRecordRow>());
        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var tierLists = new Mock<ITierListRepository>();
        var mediator = new Mock<IMediator>();
        var bus = new Mock<IBus>();
        var saga = new LeaderboardSweepSaga(site.Object, snapshots.Object, records.Object, identity.Object,
            charts.Object, tierLists.Object, FakeDateTime.At(Now).Object,
            bus.Object, mediator.Object,
            NullLogger<LeaderboardSweepSaga>.Instance);
        return new Fixture(site, snapshots, records, tierLists, saga)
            { Charts = charts, Mediator = mediator, Identity = identity, Bus = bus };
    }

    private static readonly SnapshotRun FinishedWeek = new(PreviousSnapshotId, Now.AddDays(-14),
        Now.AddDays(-14).AddMinutes(55), false, "Sealed", 0, 0, 0, null, Now.AddDays(-14).AddMinutes(52));

    private static readonly DateTimeOffset DownloadEnded = Now.AddDays(-7).AddMinutes(57);

    private static SnapshotRun FailedRun(int id = SnapshotId, string stage = "Highlights", int daysAgo = 7) =>
        new(id, Now.AddDays(-daysAgo), null, false, stage, 0, 0, 0, "Execution Timeout Expired",
            Now.AddDays(-daysAgo).AddMinutes(57));

    private static Fixture ArrangeFinish(params SnapshotRun[] unfinished)
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.GetUnfinishedRuns(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(unfinished);
        f.Snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(FinishedWeek);
        f.Snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(FinishedWeek);
        f.Identity.Setup(i => i.WriteFindings(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());
        f.Identity.Setup(i => i.GetFindings(It.IsAny<MixEnum>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());
        return f;
    }

    private static ConsumeContext<FinishLeaderboardRunCommand> FinishContext(int snapshotId = SnapshotId)
    {
        var ctx = new Mock<ConsumeContext<FinishLeaderboardRunCommand>>();
        ctx.SetupGet(c => c.Message).Returns(new FinishLeaderboardRunCommand(MixEnum.Phoenix2, snapshotId));
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    private static async IAsyncEnumerable<OfficialChartBoardResult> ToAsync(
        IEnumerable<OfficialChartBoardResult> boards,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var board in boards)
        {
            yield return board;
            await Task.Yield();
        }
    }

    private static ConsumeContext<StartLeaderboardImportCommand> Context(MixEnum mix = MixEnum.Phoenix2)
    {
        var ctx = new Mock<ConsumeContext<StartLeaderboardImportCommand>>();
        ctx.SetupGet(c => c.Message).Returns(new StartLeaderboardImportCommand(mix));
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    private static Fixture ArrangeRename(int mergeCount = 1)
    {
        var f = Arrange();
        var boards = Enumerable.Range(0, mergeCount)
            .SelectMany(g => Enumerable.Range(1, 6).Select(i => g * 6 + i))
            .Select(id => new BoardDimension(id, LeaderboardTypes.Chart, $"Board {id}", Guid.NewGuid(),
                "Single", 24))
            .ToArray();
        PlacementRow[] Rows(int firstPlayerId) => boards
            .Select(b => new PlacementRow(b.Id, firstPlayerId + (b.Id - 1) / 6, 3, 950000 + b.Id))
            .ToArray();

        f.Snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(boards);
        f.Snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(PreviousSnapshotId, Now.AddDays(-7), Now.AddDays(-7), false,
                "Done", 0, 0, 0, null));
        f.Snapshots.Setup(s => s.GetPlacements(PreviousSnapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(Rows(11));
        f.Snapshots.Setup(s => s.GetPlacements(SnapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(Rows(22));
        f.Snapshots.Setup(s => s.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, mergeCount)
                .SelectMany(g => new[]
                {
                    new PlayerDimension(11 + g, $"OLDTAG{g}", null, null),
                    new PlayerDimension(22 + g, $"NEWTAG{g}", null, null)
                }).ToArray());
        f.Identity.Setup(i => i.WriteFindings(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, IReadOnlyCollection<RenameProposal> findings, CancellationToken _) =>
                findings.Select((p, i) => p with { Id = 700 + i, Mix = mix }).ToArray());
        f.Identity.Setup(i => i.GetFindings(It.IsAny<MixEnum>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, mergeCount)
                .Select(g => new RenameProposal(700 + g, 11 + g, 22 + g, $"OLDTAG{g}", $"NEWTAG{g}",
                    VanishVerdicts.Merge, RenameEvidence.None, ProposalStatuses.Pending, SnapshotId,
                    MixEnum.Phoenix2))
                .ToArray());
        return f;
    }

    [Fact]
    [Trait("Verifies", "RENAME-007")]
    [Trait("Verifies", "SWEEP-003")]
    public async Task AConclusiveRenameMergesWithinTheSweep()
    {
        var f = ArrangeRename();

        await f.Saga.Consume(Context());

        f.Mediator.Verify(m => m.Send(
            It.Is<AcceptRenameProposalCommand>(c => c.ProposalId == 700 && c.Unattended),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-007")]
    public async Task OneFailedMergeCostsNeitherTheOthersNorTheSeal()
    {
        var f = ArrangeRename(mergeCount: 3);
        f.Mediator.Setup(m => m.Send(It.Is<AcceptRenameProposalCommand>(c => c.ProposalId == 701),
            It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("deadlock"));

        await f.Saga.Consume(Context());

        f.Mediator.Verify(m => m.Send(It.Is<AcceptRenameProposalCommand>(c => c.ProposalId == 702),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.Seal(SnapshotId, Now, It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.MarkFailed(It.IsAny<int>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-007")]
    public async Task AConclusiveFindingStrandedByAnEarlierFailureMergesOnTheNextSweep()
    {
        var f = ArrangeRename();
        f.Identity.Setup(i => i.WriteFindings(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());

        await f.Saga.Consume(Context());

        f.Mediator.Verify(m => m.Send(It.Is<AcceptRenameProposalCommand>(c => c.ProposalId == 700),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-007")]
    public async Task ATagWithNothingToMergeIntoIsRecordedAndLeftAlone()
    {
        var f = ArrangeRename();
        f.Snapshots.Setup(s => s.GetPlacements(SnapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PlacementRow>());
        f.Identity.Setup(i => i.GetFindings(It.IsAny<MixEnum>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());

        await f.Saga.Consume(Context());

        f.Identity.Verify(i => i.WriteFindings(It.IsAny<MixEnum>(),
            It.Is<IReadOnlyCollection<RenameProposal>>(p =>
                p.Count == 1 && p.Single().Verdict == VanishVerdicts.DroppedOff),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.IsAny<AcceptRenameProposalCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-001")]
    [Trait("Verifies", "SWEEP-003")]
    [Trait("Verifies", "SWEEP-013")]
    public async Task ABaselineSweepExplainsNothing()
    {
        var f = ArrangeRename();
        f.Snapshots.Setup(s => s.AnySealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await f.Saga.Consume(Context());

        f.Identity.Verify(i => i.WriteFindings(It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TheDebutCheckAsksOnlyAboutPlayersMissingFromLastWeek()
    {
        var f = Arrange();
        var board = new BoardDimension(1, LeaderboardTypes.Chart, "Board 1", Guid.NewGuid(), "Single", 24);
        f.Snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { board });
        f.Snapshots.Setup(s => s.GetSealedBefore(It.IsAny<MixEnum>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(PreviousSnapshotId, Now.AddDays(-7), Now.AddDays(-7), false,
                "Sealed", 0, 0, 0, null));
        f.Snapshots.Setup(s => s.GetPlacements(PreviousSnapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { new PlacementRow(1, 11, 1, 990000) });
        f.Snapshots.Setup(s => s.GetPlacements(SnapshotId, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new PlacementRow(1, 11, 1, 991000), new PlacementRow(1, 33, 2, 980000) });
        f.Identity.Setup(i => i.WriteFindings(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());
        f.Identity.Setup(i => i.GetFindings(It.IsAny<MixEnum>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.GetSeenPlayerIds(MixEnum.Phoenix2, SnapshotId, PlacementScope.OfficialOnly,
            It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 33 })),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.Seal(SnapshotId, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    private const int OnEveryBoard = 11;
    private const int OnTheRanking = 22;
    private const int BrandNew = 33;
    private const int BackAgain = 44;

    private static Fixture ArrangeDebuts(out List<HighlightRow> written)
    {
        var f = Arrange();
        PlacementRow Ranked(int playerId, int place) => new(1, playerId, place, 18000m - place);
        PlacementRow Charted(int playerId, int place) => new(2, playerId, place, 990000 - place);
        void Week(int snapshotId, params PlacementRow[] rows) => f.Snapshots.Setup(s => s.GetPlacements(snapshotId,
            PlacementScope.OfficialOnly, It.IsAny<CancellationToken>())).ReturnsAsync(rows);
        SnapshotRun Finished(int snapshotId, int weeksAgo) => new(snapshotId, Now.AddDays(-7 * weeksAgo),
            Now.AddDays(-7 * weeksAgo).AddMinutes(55), false, "Sealed", 0, 0, 0, null);

        f.Snapshots.Setup(s => s.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(1, LeaderboardTypes.Rating, "PUMBILITY", null, null, null),
                new BoardDimension(2, LeaderboardTypes.Chart, "Board 2", Guid.NewGuid(), "Single", 24)
            });
        Week(PreviousSnapshotId - 1, Charted(OnEveryBoard, 1), Charted(BackAgain, 2), Ranked(OnTheRanking, 1));
        Week(PreviousSnapshotId, Charted(OnEveryBoard, 1), Ranked(OnTheRanking, 1));
        Week(SnapshotId, Charted(OnEveryBoard, 1), Charted(OnTheRanking, 2), Charted(BrandNew, 3),
            Charted(BackAgain, 4), Ranked(OnTheRanking, 1));

        var lastWeek = Finished(PreviousSnapshotId, 1);
        f.Snapshots.Setup(s => s.GetSealedBefore(MixEnum.Phoenix2, SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lastWeek);
        f.Snapshots.Setup(s => s.GetSealedAscending(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Finished(PreviousSnapshotId - 1, 2), lastWeek, Finished(SnapshotId, 0) });
        f.Snapshots.Setup(s => s.GetSeenPlayerIds(MixEnum.Phoenix2, SnapshotId, PlacementScope.OfficialOnly,
                It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, int _, PlacementScope _, IReadOnlyCollection<int> asked, CancellationToken _) =>
                asked.Where(id => id is OnEveryBoard or BackAgain).ToHashSet());
        f.Identity.Setup(i => i.WriteFindings(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyCollection<RenameProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());
        f.Identity.Setup(i => i.GetFindings(It.IsAny<MixEnum>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RenameProposal>());

        var rows = written = new List<HighlightRow>();
        f.Records.Setup(r => r.WriteHighlights(SnapshotId, MixEnum.Phoenix2,
                It.IsAny<IReadOnlyCollection<HighlightRow>>(), false, It.IsAny<CancellationToken>()))
            .Callback<int, MixEnum, IReadOnlyCollection<HighlightRow>, bool, CancellationToken>(
                (_, _, highlights, _, _) => rows.AddRange(highlights))
            .Returns(Task.CompletedTask);
        return f;
    }

    private static void AssertTheRankedAndTheBrandNewDebuted(IReadOnlyCollection<HighlightRow> written)
    {
        Assert.Equal(new int?[] { OnTheRanking, BrandNew },
            written.Where(h => h.Kind == HighlightKinds.Debut).OrderBy(h => h.SortOrder).Select(h => h.PlayerId));
        Assert.Equal(2, Assert.Single(written, h => h.Kind == HighlightKinds.WeeklyPulse).Level);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    public async Task APlayerKnownOnlyFromTheRankingDebutsOnTheirFirstChartBoard()
    {
        var f = ArrangeDebuts(out var written);

        await f.Saga.Consume(Context());

        AssertTheRankedAndTheBrandNewDebuted(written);
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    [Trait("Verifies", "OFFICIAL-018")]
    public async Task TheRebuildCallsTheDebutsTheImportCalled()
    {
        var f = ArrangeDebuts(out var written);
        var rebuild = new Mock<ConsumeContext<RebuildWeeklyHighlightsCommand>>();
        rebuild.SetupGet(c => c.Message).Returns(new RebuildWeeklyHighlightsCommand(MixEnum.Phoenix2));
        rebuild.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await f.Saga.Consume(rebuild.Object);

        AssertTheRankedAndTheBrandNewDebuted(written);
    }

    [Fact]
    public async Task ABaselineSweepJudgesNoDebuts()
    {
        var f = Arrange(hasSealed: false);

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.GetSeenPlayerIds(It.IsAny<MixEnum>(), It.IsAny<int>(),
            It.IsAny<PlacementScope>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-012")]
    [Trait("Verifies", "SWEEP-015")]
    public async Task FinishingAFailedRunPublishesItsWeekDatedToWhenItsDownloadEnded()
    {
        var f = ArrangeFinish(FailedRun());

        await f.Saga.Consume(FinishContext());

        f.Records.Verify(r => r.DeleteHighlights(SnapshotId, false, It.IsAny<CancellationToken>()), Times.Once);
        f.Records.Verify(r => r.WriteHighlights(SnapshotId, MixEnum.Phoenix2,
            It.IsAny<IReadOnlyCollection<HighlightRow>>(), false, It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.Seal(SnapshotId, DownloadEnded, It.IsAny<CancellationToken>()), Times.Once);
        f.Bus.Verify(b => b.Publish(It.Is<OfficialSnapshotSealedEvent>(e => e.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.CreateRun(It.IsAny<MixEnum>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Site.Verify(s => s.GetRatingBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public async Task ARunWhoseDownloadNeverFinishedIsNotFinished()
    {
        var f = ArrangeFinish(FailedRun(stage: "ChartBoards"));

        await f.Saga.Consume(FinishContext());

        f.Records.Verify(r => r.DeleteHighlights(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
        f.Snapshots.Verify(s => s.Seal(It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public async Task AReTriggerCannotJumpTheSundayBeforeIt()
    {
        var sunday = FailedRun();
        var tuesday = FailedRun(SnapshotId + 1, daysAgo: 5);
        var f = ArrangeFinish(sunday, tuesday);

        await f.Saga.Consume(FinishContext(tuesday.Id));

        f.Snapshots.Verify(s => s.Seal(It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-016")]
    public async Task AFinishPressedWhileTheRunStillWorksOutItsWeekWaitsAndDoesNothing()
    {
        var f = Arrange();
        var isWorking = new TaskCompletionSource();
        var letItSeal = new TaskCompletionSource();
        f.Snapshots.Setup(s => s.GetUnfinishedRuns(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SnapshotRun>());
        f.Snapshots.Setup(s => s.Seal(SnapshotId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                isWorking.SetResult();
                await letItSeal.Task;
            });

        var run = f.Saga.Consume(Context());
        await isWorking.Task;
        var press = f.Saga.Consume(FinishContext());
        f.Snapshots.Verify(s => s.GetUnfinishedRuns(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        letItSeal.SetResult();
        await Task.WhenAll(run, press);

        f.Snapshots.Verify(s => s.Seal(SnapshotId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-016")]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task AFinishThatFailsLeavesTheRunUnsealedWithTheNewError()
    {
        var f = ArrangeFinish(FailedRun());
        f.Snapshots.Setup(s => s.GetPlacements(SnapshotId, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Saga.Consume(FinishContext()));

        f.Snapshots.Verify(s => s.MarkFailed(SnapshotId, It.Is<string>(e => e.Contains("boom")),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.Seal(It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
        f.Bus.Verify(b => b.Publish(It.IsAny<OfficialSnapshotSealedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-003")]
    public async Task SweepSealsTheSnapshotAfterAllStages()
    {
        var f = Arrange();

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.Seal(SnapshotId, Now, It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.MarkFailed(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-007")]
    [Trait("Verifies", "SWEEP-014")]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task SweepMarksTheRunFailedAndNeverSealsWhenAStageThrows()
    {
        var f = Arrange();
        f.Site.Setup(s => s.GetRatingBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("site down"));

        await Assert.ThrowsAsync<HttpRequestException>(() => f.Saga.Consume(Context()));

        f.Snapshots.Verify(s => s.MarkFailed(SnapshotId, It.Is<string>(e => e.Contains("site down")),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.Seal(It.IsAny<int>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-002")]
    public async Task SweepSkipsEntirelyWhenARunIsAlreadyInFlight()
    {
        var f = Arrange(unsealedInFlight: true);

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.CreateRun(It.IsAny<MixEnum>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Snapshots.Verify(s => s.HasLiveRun(MixEnum.Phoenix2, Now - TimeSpan.FromMinutes(15),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-013")]
    public async Task FirstSweepForAMixRunsAsBaseline()
    {
        var f = Arrange(hasSealed: false);

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.CreateRun(MixEnum.Phoenix2, true, Now, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-006")]
    public async Task RatingBoardsWriteOlympicPlacementsWithDecimalValues()
    {
        var f = Arrange(ratingBoards: new[]
        {
            new RatingBoardEntry("PUMBILITY", "alice", 17418.45m),
            new RatingBoardEntry("PUMBILITY", "bob", 17418.45m),
            new RatingBoardEntry("PUMBILITY", "carol", 16000.10m)
        });
        IReadOnlyCollection<PlacementRow>? captured = null;
        f.Snapshots.Setup(s => s.WritePlacements(SnapshotId, It.IsAny<IReadOnlyCollection<PlacementRow>>(),
                It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyCollection<PlacementRow>, CancellationToken>((_, rows, _) => captured = rows)
            .Returns(Task.CompletedTask);

        await f.Saga.Consume(Context());

        Assert.NotNull(captured);
        var places = captured!.OrderBy(r => r.PlayerId).Select(r => r.Place).ToArray();
        Assert.Equal(new[] { 1, 1, 3 }, places);
        Assert.Equal(17418.45m, captured!.First().Score);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-005")]
    public async Task ChartBoardsWritePlacementsCarryTheChartOnTheBoardDimension()
    {
        var chart = new ChartBuilder().WithLevel(26).WithType(ChartType.Double).Build();
        var f = Arrange(chartBoards: new[]
        {
            new OfficialChartBoardResult(1, 1, chart, null, new[]
            {
                new OfficialChartLeaderboardEntry("alice", chart, 997342,
                    new Uri("https://example.invalid/alice.png")),
                new OfficialChartLeaderboardEntry("bob", chart, 990000,
                    new Uri("https://example.invalid/bob.png"))
            })
        });

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart,
            It.Is<string>(n => n.Contains(chart.Song.Name)), chart.Id, chart.Type.ToString(), (int)chart.Level,
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.WritePlacements(SnapshotId,
            It.Is<IReadOnlyCollection<PlacementRow>>(rows => rows.Count == 2 &&
                                                             rows.Any(r => r.Place == 1 && r.Score == 997342)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-007")]
    public async Task SkippedBoardsCountWithoutKillingTheSweep()
    {
        var chart = new ChartBuilder().WithLevel(24).WithType(ChartType.Single).Build();
        var f = Arrange(chartBoards: new[]
        {
            new OfficialChartBoardResult(1, 2, null, "no catalog chart: Mystery S24",
                Array.Empty<OfficialChartLeaderboardEntry>()),
            new OfficialChartBoardResult(2, 2, chart, null, new[]
            {
                new OfficialChartLeaderboardEntry("alice", chart, 950000,
                    new Uri("https://example.invalid/alice.png"))
            })
        });

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.UpdateProgress(SnapshotId, "ChartBoards", 2, 1, 1,
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        f.Snapshots.Verify(s => s.Seal(SnapshotId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-001")]
    [Trait("Verifies", "POPULAR-003")]
    [Trait("Verifies", "POPULAR-006")]
    public async Task PopularityWritesRankedRowsOnlyButCategorizesEverything()
    {
        var ranked = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var unranked = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var f = Arrange(popularity: new[]
        {
            new ChartPopularityLeaderboardEntry(ranked, 5, new Uri("https://example.invalid/a.png")),
            new ChartPopularityLeaderboardEntry(unranked, -1, new Uri("https://example.invalid/b.png"))
        });

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.WritePopularity(SnapshotId,
            It.Is<IReadOnlyCollection<(Guid ChartId, int Place)>>(rows =>
                rows.Count == 1 && rows.First().ChartId == ranked.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        f.TierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix2,
            It.Is<SongTierListEntry>(e => e.ChartId == unranked.Id && e.Category == TierListCategory.Unrecorded),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CTIER-011")]
    public async Task ChartBoardScoresStillFeedTheOfficialScoresTierList()
    {
        var chart = new ChartBuilder().WithLevel(22).WithType(ChartType.Single).Build();
        var f = Arrange(chartBoards: new[]
        {
            new OfficialChartBoardResult(1, 1, chart, null, new[]
            {
                new OfficialChartLeaderboardEntry("alice", chart, 970000,
                    new Uri("https://example.invalid/alice.png"))
            })
        });

        await f.Saga.Consume(Context());

        f.TierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix2,
            It.Is<SongTierListEntry>(e =>
                (string)e.TierListName == "Official Scores" && e.ChartId == chart.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-012")]
    public async Task LastImportTimestampReadsTheLatestSeal()
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(3, Now.AddDays(-7), Now.AddDays(-7).AddMinutes(40), false, "Sealed",
                600, 598, 2, null));

        var result = await f.Saga.Handle(new GetLastLeaderboardImportTimestampQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(Now.AddDays(-7).AddMinutes(40), result);
    }
    [Fact]
    [Trait("Verifies", "SWEEP-007")]
    [Trait("Verifies", "SWEEP-020")]
    public async Task UnmappedChartsLandInTheMissingChartsInbox()
    {
        var chart = new ChartBuilder().WithLevel(24).WithType(ChartType.Single).Build();
        var f = Arrange(chartBoards: new[]
        {
            new OfficialChartBoardResult(1, 2, null, "no catalog chart: Mystery Song Double 27",
                Array.Empty<OfficialChartLeaderboardEntry>(),
                new MissingChartSighting("Mystery Song", "Double", 27)),
            new OfficialChartBoardResult(2, 2, chart, null, new[]
            {
                new OfficialChartLeaderboardEntry("alice", chart, 950000,
                    new Uri("https://example.invalid/alice.png"))
            })
        });

        await f.Saga.Consume(Context());

        f.Snapshots.Verify(s => s.UpsertMissingCharts(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<MissingChartSighting>>(m =>
                m.Count == 1 && m.First().SongName == "Mystery Song" && m.First().Level == 27),
            Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-021")]
    public async Task MissingChartsResolveByDeletingTheRow()
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.GetMissingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new MissingChartRow(7, "Mystery Song", "Double", 27, Now.AddDays(-7), Now)
            });

        var inbox = await f.Saga.Handle(new GetMissingChartsQuery(MixEnum.Phoenix2), CancellationToken.None);
        await f.Saga.Handle(new ResolveMissingChartCommand(inbox.Single().Id), CancellationToken.None);

        Assert.Equal("Mystery Song", inbox.Single().SongName);
        Assert.Equal(27, inbox.Single().Level);
        f.Snapshots.Verify(s => s.DeleteMissingChart(7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-004")]
    public async Task PopularityRefreshReattachesToTheLatestSealedSnapshot()
    {
        var ranked = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var f = Arrange(popularity: new[]
        {
            new ChartPopularityLeaderboardEntry(ranked, 3, new Uri("https://example.invalid/a.png"))
        });
        f.Snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(41, Now.AddMinutes(-90), Now.AddMinutes(-50), false, "Sealed",
                600, 600, 0, null));
        var refresh = new Mock<ConsumeContext<RefreshPopularityCommand>>();
        refresh.SetupGet(c => c.Message).Returns(new RefreshPopularityCommand(MixEnum.Phoenix2));
        refresh.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await f.Saga.Consume(refresh.Object);

        f.Snapshots.Verify(s => s.DeletePopularity(41, It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.WritePopularity(41,
            It.Is<IReadOnlyCollection<(Guid ChartId, int Place)>>(rows =>
                rows.Count == 1 && rows.First().ChartId == ranked.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        f.TierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix2,
            It.Is<SongTierListEntry>(e => (string)e.TierListName == "Popularity"),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Snapshots.Verify(s => s.CreateRun(It.IsAny<MixEnum>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Snapshots.Verify(s => s.Seal(It.IsAny<int>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-004")]
    public async Task PopularityRefreshWithoutASealedSnapshotDoesNothing()
    {
        var f = Arrange();
        f.Snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnapshotRun?)null);
        var refresh = new Mock<ConsumeContext<RefreshPopularityCommand>>();
        refresh.SetupGet(c => c.Message).Returns(new RefreshPopularityCommand(MixEnum.Phoenix2));
        refresh.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await f.Saga.Consume(refresh.Object);

        f.Snapshots.Verify(s => s.DeletePopularity(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        f.Snapshots.Verify(s => s.WritePopularity(It.IsAny<int>(),
            It.IsAny<IReadOnlyCollection<(Guid ChartId, int Place)>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
