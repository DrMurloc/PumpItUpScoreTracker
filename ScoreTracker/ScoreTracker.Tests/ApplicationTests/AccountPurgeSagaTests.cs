using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Messages;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class AccountPurgeSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IMergeRequestRepository> _merges = new();
    private readonly Mock<IAccountDeletionRepository> _deletions = new();
    private readonly Mock<IAccountPurgeRepository> _purge = new();
    private readonly Mock<IScoreLeftoverReader> _scores = new();
    private readonly Mock<ConsumeContext<ProcessAccountPurgesCommand>> _context = new();
    private readonly Mock<ILogger<AccountPurgeSaga>> _logger = new();
    private readonly List<string> _steps = new();
    private readonly AccountPurgeSaga _saga;

    public AccountPurgeSagaTests()
    {
        _context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        _context.Setup(c => c.Publish(It.IsAny<AccountPurgeStartedEvent>(), It.IsAny<CancellationToken>()))
            .Callback((AccountPurgeStartedEvent e, CancellationToken _) => _steps.Add($"announce {e.RetiredUserId}"))
            .Returns(Task.CompletedTask);
        _purge.Setup(p => p.DeleteIdentityData(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback((Guid userId, CancellationToken _) => _steps.Add($"delete {userId}"))
            .Returns(Task.CompletedTask);
        _merges.Setup(m => m.Save(It.IsAny<MergeRequest>(), It.IsAny<CancellationToken>()))
            .Callback((MergeRequest merge, CancellationToken _) => _steps.Add($"{merge.State} {merge.RetiredUserId}"))
            .Returns(Task.CompletedTask);
        _saga = new AccountPurgeSaga(_merges.Object, _deletions.Object, _purge.Object, _scores.Object,
            FakeDateTime.At(Now).Object, _logger.Object);
    }

    [Fact]
    [Trait("Verifies", "PURGE-002")]
    public async Task AnAccountThatFailsIsLoggedAndEveryoneAfterItHasTheirPass()
    {
        var stuck = DeletionDueSince(Now.AddDays(-9));
        var asked = DeletionDueSince(Now.AddDays(-2));
        var alsoStuck = MergeDueSince(Now.AddDays(-60), MergeState.Purging);
        var merged = MergeDueSince(Now.AddDays(-1), MergeState.Active);
        Due(new[] { stuck, asked }, new[] { alsoStuck, merged });
        var tooSlow = new TimeoutException("the statement ran past its time");
        _purge.Setup(p => p.DeleteIdentityData(stuck.UserId, It.IsAny<CancellationToken>())).ThrowsAsync(tooSlow);
        _purge.Setup(p => p.DeleteUser(alsoStuck.RetiredUserId, It.IsAny<CancellationToken>())).ThrowsAsync(tooSlow);

        await _saga.Consume(_context.Object);

        Assert.Contains($"delete {asked.UserId}", _steps);
        Assert.Contains($"delete {merged.RetiredUserId}", _steps);
        _deletions.Verify(d => d.Save(It.IsAny<AccountDeletionRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.DoesNotContain($"{MergeState.Purged} {alsoStuck.RetiredUserId}", _steps);
        foreach (var userId in new[] { stuck.UserId, alsoStuck.RetiredUserId })
            _logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((said, _) => said.ToString()!.Contains(userId.ToString())), tooSlow,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PURGE-002")]
    public async Task StoppingTheSiteEndsTheRunBeforeTheNextAccount()
    {
        var first = DeletionDueSince(Now.AddDays(-3));
        var second = DeletionDueSince(Now.AddDays(-2));
        Due(new[] { first, second }, Array.Empty<MergeRequest>());
        using var stopping = new CancellationTokenSource();
        _context.SetupGet(c => c.CancellationToken).Returns(stopping.Token);
        _purge.Setup(p => p.DeleteIdentityData(first.UserId, It.IsAny<CancellationToken>()))
            .Callback(stopping.Cancel).ThrowsAsync(new OperationCanceledException(stopping.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _saga.Consume(_context.Object));

        Assert.DoesNotContain($"announce {second.UserId}", _steps);
    }

    [Fact]
    [Trait("Verifies", "MERGE-013")]
    [Trait("Verifies", "PURGE-003")]
    public async Task FirstFirePublishesPurgeEventDeletesIdentityDataAndKeepsTheUserRow()
    {
        var merge = MergeDueSince(Now.AddDays(-1), MergeState.Active);
        _merges.Setup(m => m.GetPurgeable(Now, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { merge });

        await _saga.Consume(_context.Object);

        _context.Verify(c => c.Publish(It.Is<AccountPurgeStartedEvent>(e =>
            e.RetiredUserId == merge.RetiredUserId), It.IsAny<CancellationToken>()), Times.Once);
        _purge.Verify(p => p.DeleteIdentityData(merge.RetiredUserId, It.IsAny<CancellationToken>()), Times.Once);
        _purge.Verify(p => p.DeleteUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _merges.Verify(m => m.Save(It.Is<MergeRequest>(saved => saved.State == MergeState.Purging),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PURGE-008")]
    public async Task AWeekOfRefiresLaterTheUserRowFallsAndTheMergeIsPurged()
    {
        var merge = MergeDueSince(Now.AddDays(-8), MergeState.Purging);
        _merges.Setup(m => m.GetPurgeable(Now, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { merge });

        await _saga.Consume(_context.Object);

        _context.Verify(c => c.Publish(It.IsAny<AccountPurgeStartedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _purge.Verify(p => p.DeleteUser(merge.RetiredUserId, It.IsAny<CancellationToken>()), Times.Once);
        _merges.Verify(m => m.Save(It.Is<MergeRequest>(saved =>
                saved.State == MergeState.Purged && saved.PurgedAt == Now),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PURGE-008")]
    public async Task OnceTheWeekIsOverTheAccountIsRemovedIfNoneOfItsScoresAreLeft()
    {
        var asked = DeletionDueSince(Now.AddDays(-7)) with { GameTag = "SIXTEEN" };
        var done = asked with { PurgedAt = Now, GameTag = null };
        Due(new[] { asked }, Array.Empty<MergeRequest>());

        await _saga.Consume(_context.Object);

        _purge.Verify(p => p.DeleteUser(asked.UserId, It.IsAny<CancellationToken>()), Times.Once);
        _deletions.Verify(d => d.Save(done, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PURGE-008")]
    public async Task AnAccountWithScoresLeftHasItsPassAndStaysHoweverLongItsWeekHasBeenOver()
    {
        var asked = DeletionDueSince(Now.AddDays(-7));
        var merged = MergeDueSince(Now.AddDays(-60), MergeState.Purging);
        var firstPass = MergeDueSince(Now.AddDays(-40), MergeState.Active);
        Due(new[] { asked }, new[] { merged, firstPass });
        _scores.Setup(s => s.HasScores(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await _saga.Consume(_context.Object);

        foreach (var userId in new[] { asked.UserId, merged.RetiredUserId, firstPass.RetiredUserId })
        {
            Assert.Contains($"announce {userId}", _steps);
            Assert.Contains($"delete {userId}", _steps);
        }

        _purge.Verify(p => p.DeleteUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _deletions.Verify(d => d.Save(It.IsAny<AccountDeletionRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _merges.Verify(m => m.Save(It.IsAny<MergeRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains($"{MergeState.Purging} {firstPass.RetiredUserId}", _steps);
    }

    private void Due(IEnumerable<AccountDeletionRequest> asked, IEnumerable<MergeRequest> merged)
    {
        _deletions.Setup(d => d.GetPurgeable(Now, It.IsAny<CancellationToken>())).ReturnsAsync(asked);
        _merges.Setup(m => m.GetPurgeable(Now, It.IsAny<CancellationToken>())).ReturnsAsync(merged);
    }

    private static AccountDeletionRequest DeletionDueSince(DateTimeOffset purgeAfter)
    {
        return new AccountDeletionRequest(Guid.NewGuid(), Guid.NewGuid(), purgeAfter.AddDays(-7), purgeAfter, null, null,
            true, null);
    }

    private static MergeRequest MergeDueSince(DateTimeOffset purgeAfter, MergeState state)
    {
        return new MergeRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Array.Empty<ExternalLoginRecord>(), new RetiredUserSnapshot(true, null), state,
            purgeAfter.AddDays(-30), purgeAfter, state == MergeState.Purging ? purgeAfter : null);
    }
}
