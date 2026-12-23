using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Application;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetXXBestChartAttemptsHandlerTests
{
    private static readonly DateTimeOffset Added = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    private static readonly Name Crew = Name.From("Example Crew");

    private readonly Mock<IXXChartAttemptRepository> _attempts = new();
    private readonly Mock<ICommunityReader> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IRivalRepository> _rivals = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly BestXXChartAttempt[] _scores = { new(new ChartBuilder().WithMix(MixEnum.XX).Build(), null) };
    private readonly GetXXBestChartAttemptsHandler _handler;

    public GetXXBestChartAttemptsHandlerTests()
    {
        _communities.Setup(c => c.GetUserCommunityMembers(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, IReadOnlyList<Guid>>());
        _rivals.Setup(r => r.GetRivalsOwnedBy(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalEdge>());
        _handler = new GetXXBestChartAttemptsHandler(_attempts.Object, _users.Object,
            new PlayerVisibilityReader(_communities.Object, _rivals.Object), _currentUser.Object);
    }

    private User PlayerWithScores(bool isPublic, MixEnum mix = MixEnum.XX)
    {
        var player = new UserBuilder().WithName("PlayerOne").WithIsPublic(isPublic).Build();
        _users.Setup(u => u.GetUser(player.Id, It.IsAny<CancellationToken>())).ReturnsAsync(player);
        _attempts.Setup(a => a.GetBestAttempts(player.Id, mix, It.IsAny<CancellationToken>())).ReturnsAsync(_scores);
        return player;
    }

    private void SignIn(User? viewer)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(viewer != null);
        if (viewer != null) _currentUser.SetupGet(c => c.User).Returns(viewer);
    }

    private void GivenRival(User holder, User rival)
    {
        _rivals.Setup(r => r.GetRivalsOwnedBy(holder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RivalEdge(Guid.NewGuid(), holder.Id, rival.Id, null, Added) });
    }

    private void GivenCommunity(params User[] members)
    {
        foreach (var member in members)
            _communities.Setup(c => c.GetUserCommunityMembers(member.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Name, IReadOnlyList<Guid>>
                    { [Crew] = members.Select(m => m.Id).ToArray() });
    }

    [Theory]
    [InlineData("a visitor", false)]
    [InlineData("a stranger", false)]
    [InlineData("the player who rivals them", true)]
    [InlineData("the player they rival", false)]
    [InlineData("a member of their community", true)]
    [InlineData("themselves", true)]
    [Trait("Verifies", "VISIBLE-002")]
    [Trait("Verifies", "BOARDS-010")]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "MERGE-007")]
    public async Task APrivatePlayersScoresGoToWhoeverMaySeeThem(string who, bool seen)
    {
        var hidden = PlayerWithScores(isPublic: false);
        var viewer = who switch
        {
            "a visitor" => null,
            "themselves" => hidden,
            _ => new UserBuilder().WithName("PlayerTwo").Build()
        };
        if (who == "the player who rivals them") GivenRival(viewer!, hidden);
        if (who == "the player they rival") GivenRival(hidden, viewer!);
        if (who == "a member of their community") GivenCommunity(hidden, viewer!);
        SignIn(viewer);

        var scores = await _handler.Handle(new GetXXBestChartAttemptsQuery(hidden.Id), CancellationToken.None);

        Assert.Equal(seen ? _scores : Array.Empty<BestXXChartAttempt>(), scores);
        _attempts.Verify(a => a.GetBestAttempts(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()),
            seen ? Times.Once : Times.Never);
    }

    [Theory]
    [InlineData("a visitor")]
    [InlineData("a stranger")]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task APublicPlayersScoresGoToEveryone(string who)
    {
        var player = PlayerWithScores(isPublic: true);
        SignIn(who == "a visitor" ? null : new UserBuilder().WithName("PlayerTwo").Build());

        Assert.Equal(_scores,
            await _handler.Handle(new GetXXBestChartAttemptsQuery(player.Id), CancellationToken.None));
    }

    [Fact]
    public async Task AnAccountThatIsGoneHasNoScores()
    {
        Assert.Empty(await _handler.Handle(new GetXXBestChartAttemptsQuery(Guid.NewGuid()), CancellationToken.None));
        _attempts.Verify(a => a.GetBestAttempts(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TheScoresAreThoseOfTheMixAskedFor()
    {
        var player = PlayerWithScores(isPublic: true, MixEnum.Fiesta2);

        Assert.Equal(_scores, await _handler.Handle(new GetXXBestChartAttemptsQuery(player.Id, MixEnum.Fiesta2),
            CancellationToken.None));
    }
}
