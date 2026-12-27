using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class AccountMergeSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 3, 12, 0, 0, TimeSpan.Zero);

    private readonly User _survivor = new UserBuilder().WithGameTag("KEEPER").Build();
    private readonly User _retired = new UserBuilder().WithGameTag("SPOOKZ").WithIsPublic(true).FromState("OR").Build();

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IMergeRequestRepository> _merges = new();
    private readonly Mock<IBus> _bus = new();
    private readonly AccountMergeSaga _saga;

    public AccountMergeSagaTests()
    {
        _currentUser.Setup(c => c.User).Returns(_survivor);
        _users.Setup(u => u.GetUser(_survivor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_survivor);
        _users.Setup(u => u.GetUser(_retired.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_retired);
        _merges.Setup(m => m.GetActiveInvolving(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MergeRequest>());
        _users.Setup(u => u.GetExternalLogins(_retired.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ExternalLoginRecord("PiuGame", "mbid:spookz") });
        _saga = new AccountMergeSaga(_currentUser.Object, _users.Object, _merges.Object, _bus.Object,
            FakeDateTime.At(Now).Object);
    }

    [Fact]
    [Trait("Verifies", "MERGE-010")]
    [Trait("Verifies", "MERGE-011")]
    [Trait("Verifies", "SIGNIN-010")]
    public async Task MergeMovesLoginsHidesRetiredRecordsRequestAndPublishesEvent()
    {
        var result = await _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _retired.Id),
            CancellationToken.None);

        Assert.Equal(_survivor.Id, result.SurvivorUserId);
        Assert.Equal(Now.AddDays(30), result.PurgeAfter);

        _users.Verify(u => u.RemoveExternalLogin(_retired.Id, "PiuGame", "mbid:spookz",
            It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.CreateExternalLogin(_survivor.Id, "PiuGame", "mbid:spookz",
            It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.SaveUser(It.Is<User>(saved =>
                saved.Id == _retired.Id && !saved.IsPublic && saved.GameTag == null &&
                saved.ClaimsInvalidatedAt == Now),
            It.IsAny<CancellationToken>()), Times.Once);
        _merges.Verify(m => m.Save(It.Is<MergeRequest>(merge =>
                merge.SurvivorUserId == _survivor.Id && merge.RetiredUserId == _retired.Id &&
                merge.State == MergeState.Active && merge.PurgeAfter == Now.AddDays(30) &&
                merge.MovedLogins.Single().ExternalId == "mbid:spookz" &&
                merge.Snapshot.IsPublic && merge.Snapshot.GameTag == "SPOOKZ"),
            It.IsAny<CancellationToken>()), Times.Once);
        _bus.Verify(b => b.Publish(It.Is<AccountsMergedEvent>(e =>
                e.SurvivorUserId == _survivor.Id && e.RetiredUserId == _retired.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MERGE-011")]
    public async Task MergeAnnouncesTheRetiredAccountIsNoLongerPublic()
    {
        await _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _retired.Id), CancellationToken.None);

        _bus.Verify(b => b.Publish(It.Is<UserUpdatedEvent>(e => e.UserId == _retired.Id && !e.IsPublic),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MERGE-015")]
    public async Task UndoAnnouncesTheRestoredVisibility()
    {
        var merge = ExistingMerge();
        _merges.Setup(m => m.Get(merge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(merge);
        _users.Setup(u => u.GetUser(_retired.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_retired with { IsPublic = false, GameTag = null });

        await _saga.Handle(new UndoAccountMergeCommand(merge.Id), CancellationToken.None);

        _bus.Verify(b => b.Publish(It.Is<UserUpdatedEvent>(e => e.UserId == _retired.Id && e.IsPublic),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-006")]
    public async Task AMergeAndItsUndoKeepTheStateAndNameNoEarlierPlace()
    {
        var merge = ExistingMerge();
        _merges.Setup(m => m.Get(merge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(merge);

        await _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _retired.Id), CancellationToken.None);
        await _saga.Handle(new UndoAccountMergeCommand(merge.Id), CancellationToken.None);

        _users.Verify(u => u.SaveUser(It.Is<User>(saved => saved.State == _retired.State), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        foreach (var isPublic in new[] { false, true })
            _bus.Verify(b => b.Publish(new UserUpdatedEvent(_retired.Id, Places.UnitedStates, isPublic, "OR", null, null),
                It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MergeRequiresTheCurrentUserToBeAParticipant()
    {
        var outsider = new UserBuilder().Build();
        _currentUser.Setup(c => c.User).Returns(outsider);

        await Assert.ThrowsAsync<InvalidAccountMergeException>(() =>
            _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _retired.Id), CancellationToken.None));
    }

    [Fact]
    public async Task MergeRejectsSelfMerge()
    {
        await Assert.ThrowsAsync<InvalidAccountMergeException>(() =>
            _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _survivor.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task MergeRejectsAccountsAlreadyInsideAGraceWindow()
    {
        _merges.Setup(m => m.GetActiveInvolving(_retired.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ExistingMerge() });

        await Assert.ThrowsAsync<InvalidAccountMergeException>(() =>
            _saga.Handle(new ExecuteAccountMergeCommand(_survivor.Id, _retired.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "MERGE-015")]
    public async Task UndoRestoresLoginsAndVisibility()
    {
        var merge = ExistingMerge();
        _merges.Setup(m => m.Get(merge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(merge);
        _users.Setup(u => u.GetUser(_retired.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_retired with { IsPublic = false, GameTag = null });

        await _saga.Handle(new UndoAccountMergeCommand(merge.Id), CancellationToken.None);

        _users.Verify(u => u.RemoveExternalLogin(_survivor.Id, "PiuGame", "mbid:spookz",
            It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.CreateExternalLogin(_retired.Id, "PiuGame", "mbid:spookz",
            It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.SaveUser(It.Is<User>(saved =>
                saved.Id == _retired.Id && saved.IsPublic && saved.GameTag != null &&
                saved.GameTag.ToString() == "SPOOKZ"),
            It.IsAny<CancellationToken>()), Times.Once);
        _merges.Verify(m => m.Save(It.Is<MergeRequest>(saved => saved.State == MergeState.Undone),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MERGE-015")]
    public async Task UndoIsSurvivorOnly()
    {
        var merge = ExistingMerge();
        _merges.Setup(m => m.Get(merge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(merge);
        _currentUser.Setup(c => c.User).Returns(new UserBuilder().Build());

        await Assert.ThrowsAsync<InvalidAccountMergeException>(() =>
            _saga.Handle(new UndoAccountMergeCommand(merge.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "MERGE-014")]
    public async Task AMergeSaysWhichMethodsItMovedEachOnceAndNeverTheirIds()
    {
        var merge = ExistingMerge() with { MovedLogins = new[] { new ExternalLoginRecord("PiuGame", "mbid:spookz"), new ExternalLoginRecord("PiuGame", "card:1"), new ExternalLoginRecord("Google", "google-id") } };
        _merges.Setup(m => m.GetActiveInvolving(_survivor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { merge });

        var record = Assert.Single(await _saga.Handle(new GetActiveAccountMergesQuery(), CancellationToken.None));

        Assert.Equal((merge.Id, _survivor.Id, _retired.Id, Now.AddDays(30)), (record.Id, record.SurvivorUserId, record.RetiredUserId, record.PurgeAfter));
        Assert.Equal(new[] { "PiuGame", "Google" }, record.MovedProviders);
    }

    private MergeRequest ExistingMerge()
    {
        return new MergeRequest(Guid.NewGuid(), _survivor.Id, _retired.Id,
            new[] { new ExternalLoginRecord("PiuGame", "mbid:spookz") },
            new RetiredUserSnapshot(true, "SPOOKZ"), MergeState.Active, Now, Now.AddDays(30), null);
    }
}
