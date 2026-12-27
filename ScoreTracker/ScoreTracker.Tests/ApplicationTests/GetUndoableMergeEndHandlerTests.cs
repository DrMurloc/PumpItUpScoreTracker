using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetUndoableMergeEndHandlerTests
{
    private static readonly DateTimeOffset Until = new(2027, 1, 8, 12, 0, 0, TimeSpan.Zero);

    private readonly Guid _me = Guid.NewGuid();
    private readonly Guid _other = Guid.NewGuid();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IAccountProofReader> _proofs = new();
    private readonly Mock<IMergeRequestRepository> _merges = new();

    public GetUndoableMergeEndHandlerTests()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(_me).Build());
        TheMergesOf(_me, Until);
        TheMergesOf(_other, Until);
    }

    private void TheMergesOf(Guid account, params DateTimeOffset[] ends)
    {
        _merges.Setup(m => m.GetActiveInvolving(account, It.IsAny<CancellationToken>())).ReturnsAsync(ends.Select(end => new MergeRequest(Guid.NewGuid(), account,
            Guid.NewGuid(), Array.Empty<ExternalLoginRecord>(), new RetiredUserSnapshot(true, null), MergeState.Active, end.AddDays(-30), end, null)).ToArray());
    }

    private Task<DateTimeOffset?> Ask(Guid account) => new GetUndoableMergeEndHandler(_currentUser.Object, _proofs.Object, _merges.Object)
        .Handle(new GetUndoableMergeEndQuery(account), CancellationToken.None);

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task APlayersOwnAccountIsAnsweredWithoutAProof()
    {
        Assert.Equal(Until, await Ask(_me));
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task AnAccountTheyJustProvedIsAnswered()
    {
        _proofs.Setup(p => p.HasProof(_me, _other)).Returns(true);

        Assert.Equal(Until, await Ask(_other));
    }

    [Fact]
    [Trait("Verifies", "MERGE-004")]
    [Trait("Verifies", "MERGE-009")]
    public async Task AnyOtherAccountGetsNothingAndItsMergesAreNotEvenRead()
    {
        _proofs.Setup(p => p.HasProof(_other, _me)).Returns(true);
        _proofs.Setup(p => p.HasProof(_me, It.Is<Guid>(id => id != _other))).Returns(true);

        Assert.Null(await Ask(_other));
        _merges.Verify(m => m.GetActiveInvolving(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task AVisitorGetsNothing()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        _proofs.Setup(p => p.HasProof(It.IsAny<Guid>(), It.IsAny<Guid>())).Returns(true);

        Assert.Null(await Ask(_me));
        Assert.Null(await Ask(_other));
        _merges.Verify(m => m.GetActiveInvolving(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task WithoutAMergeThereIsNoDayAndOfSeveralItIsTheLast()
    {
        TheMergesOf(_me);
        Assert.Null(await Ask(_me));

        TheMergesOf(_me, Until, Until.AddDays(2), Until.AddDays(-3));
        Assert.Equal(Until.AddDays(2), await Ask(_me));
    }
}
