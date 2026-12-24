using System;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PlayerIdentitySagaTests
{
    private static readonly RenameEvidence Evidence = new(50, 48, 46, 2, 1, 0, true);

    private static readonly RenameProposal Pending =
        new(4, OldPlayerId: 11, NewPlayerId: 22, "OLDTAG", "NEWTAG", VanishVerdicts.Merge, Evidence,
            ProposalStatuses.Pending, 3, MixEnum.Phoenix);

    private readonly Mock<IBus> _bus = new();

    private (Mock<IOfficialPlayerIdentityRepository> Identity, PlayerIdentitySaga Saga) Arrange(
        RenameProposal? proposal = null)
    {
        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        identity.Setup(i => i.GetProposal(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(proposal);
        return (identity,
            new PlayerIdentitySaga(identity.Object, NullLogger<PlayerIdentitySaga>.Instance, _bus.Object));
    }

    [Fact]
    [Trait("Verifies", "RENAME-008")]
    [Trait("Verifies", "RENAME-010")]
    public async Task AcceptMergesTheOldPlayerIntoTheNewAndMarksAccepted()
    {
        var (identity, saga) = Arrange(Pending);

        await saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);

        identity.Verify(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>()), Times.Once);
        identity.Verify(i => i.SetProposalStatus(Pending.Id, ProposalStatuses.Accepted,
            It.IsAny<CancellationToken>()), Times.Once);
        _bus.Verify(b => b.Publish(It.Is<OfficialPlayerRenamedEvent>(e =>
                e.Mix == MixEnum.Phoenix && e.OldTag == "OLDTAG" && e.NewTag == "NEWTAG"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-014")]
    public async Task AMergeWaitsForTheOneBeforeItAndThenFindsTheTagSettled()
    {
        var (identity, saga) = Arrange(Pending);
        var firstIsMoving = new TaskCompletionSource();
        var letItFinish = new TaskCompletionSource();
        identity.Setup(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            firstIsMoving.SetResult();
            await letItFinish.Task;
            identity.Setup(i => i.GetProposal(Pending.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Pending with { Status = ProposalStatuses.Accepted });
            return MergeOutcome.Merged;
        });

        var first = saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);
        await firstIsMoving.Task;
        var second = saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);
        identity.Verify(i => i.GetProposal(Pending.Id, It.IsAny<CancellationToken>()), Times.Once);
        letItFinish.SetResult();
        await Task.WhenAll(first, second);

        identity.Verify(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-014")]
    [Trait("Verifies", "SUPPL-013")]
    public async Task AMergeWaitsForARollUpThatIsWorking()
    {
        var (identity, saga) = Arrange(Pending);
        var rollUpIsDone = new TaskCompletionSource();
        var rollUp = BoardHistoryGate.OneAtATime(() => rollUpIsDone.Task, CancellationToken.None);

        var merge = saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);
        identity.VerifyNoOtherCalls();
        rollUpIsDone.SetResult();
        await Task.WhenAll(rollUp, merge);

        identity.Verify(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-014")]
    public async Task AMergeThatFailsLeavesTheTagWaitingAndTheNextOneFree()
    {
        var (identity, saga) = Arrange(Pending);
        identity.SetupSequence(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException())
            .ReturnsAsync(MergeOutcome.Merged);

        await Assert.ThrowsAsync<TimeoutException>(() =>
            saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None));
        identity.Verify(i => i.SetProposalStatus(It.IsAny<int>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);

        await saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);
        identity.Verify(i => i.SetProposalStatus(Pending.Id, ProposalStatuses.Accepted,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-010")]
    public async Task DismissAnnouncesNoRename()
    {
        var (_, saga) = Arrange(Pending);

        await saga.Handle(new DismissRenameProposalCommand(Pending.Id), CancellationToken.None);

        _bus.Verify(b => b.Publish(It.IsAny<OfficialPlayerRenamedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-013")]
    public async Task AcceptOnANonPendingProposalMergesNothing()
    {
        var (identity, saga) = Arrange(Pending with { Status = ProposalStatuses.Dismissed });

        await saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);

        identity.Verify(i => i.MergePlayers(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        identity.Verify(i => i.SetProposalStatus(It.IsAny<int>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-013")]
    public async Task DismissOnlyChangesTheStatus()
    {
        var (identity, saga) = Arrange(Pending);

        await saga.Handle(new DismissRenameProposalCommand(Pending.Id), CancellationToken.None);

        identity.Verify(i => i.SetProposalStatus(Pending.Id, ProposalStatuses.Dismissed,
            It.IsAny<CancellationToken>()), Times.Once);
        identity.Verify(i => i.MergePlayers(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-007")]
    public async Task AnUnattendedMergeIsRecordedAsOne()
    {
        var (identity, saga) = Arrange(Pending);

        await saga.Handle(new AcceptRenameProposalCommand(Pending.Id, true), CancellationToken.None);

        identity.Verify(i => i.MergePlayers(11, 22, It.IsAny<CancellationToken>()), Times.Once);
        identity.Verify(i => i.SetProposalStatus(Pending.Id, ProposalStatuses.AutoAccepted,
            It.IsAny<CancellationToken>()), Times.Once);
        _bus.Verify(b => b.Publish(It.IsAny<OfficialPlayerRenamedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RENAME-010")]
    [Trait("Verifies", "RENAME-013")]
    public async Task AFindingWithNoCandidateMergesNothing()
    {
        var (identity, saga) = Arrange(Pending with { NewPlayerId = null, NewUsername = null });

        await saga.Handle(new AcceptRenameProposalCommand(Pending.Id), CancellationToken.None);

        identity.Verify(i => i.MergePlayers(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _bus.Verify(b => b.Publish(It.IsAny<OfficialPlayerRenamedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RENAME-012")]
    public async Task FindingsProjectToTheAdminRecordShape()
    {
        var (identity, saga) = Arrange();
        identity.Setup(i => i.GetFindings(MixEnum.Phoenix2, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Pending });

        var records = await saga.Handle(new GetRenameProposalsQuery(MixEnum.Phoenix2), CancellationToken.None);

        var record = Assert.Single(records);
        Assert.Equal(Pending.Id, record.Id);
        Assert.Equal("OLDTAG", record.OldUsername);
        Assert.Equal("NEWTAG", record.NewUsername);
        Assert.Equal(VanishVerdicts.Merge, record.Verdict);
        Assert.Equal(46, record.ExactNonPgMatches);
        Assert.Equal(1, record.RunnerUpExactMatches);
    }

    [Fact]
    [Trait("Verifies", "RENAME-011")]
    public async Task TheDeskCanAskForTheWholePopulation()
    {
        var (identity, saga) = Arrange();
        identity.Setup(i => i.GetFindings(MixEnum.Phoenix2, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Pending with { Status = ProposalStatuses.AutoAccepted } });

        var records = await saga.Handle(new GetRenameProposalsQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(ProposalStatuses.AutoAccepted, Assert.Single(records).Status);
    }

    [Fact]
    [Trait("Verifies", "MERGE-010")]
    public async Task AccountMergesRelinkMirrorPlayersToTheSurvivor()
    {
        var (identity, saga) = Arrange();
        var retired = Guid.NewGuid();
        var survivor = Guid.NewGuid();
        var context = new Mock<ConsumeContext<AccountsMergedEvent>>();
        context.SetupGet(c => c.Message).Returns(new AccountsMergedEvent(survivor, retired));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await saga.Consume(context.Object);

        identity.Verify(i => i.RelinkUser(retired, survivor, It.IsAny<CancellationToken>()), Times.Once);
    }
}
