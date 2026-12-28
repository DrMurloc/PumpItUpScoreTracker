using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class MatchSagaTests
{
    private const string NoRole = "User is not authorized to operate this tournament's draws.";
    private const string NoOrganizer = "User is not authorized to delete this tournament's matches.";

    private static readonly DateTimeOffset Drawn = new(2026, 12, 25, 22, 0, 0, TimeSpan.Zero);

    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IDrawRepository> _draws = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly MatchSaga _saga;
    private readonly Guid _tournament = Guid.NewGuid();
    private readonly User _user = new UserBuilder().Build();

    private DrawDto _match;

    public MatchSagaTests()
    {
        _match = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix2, _tournament,
            [new DrawCardDto(Guid.NewGuid(), Guid.NewGuid(), 1, DrawCardState.Vetoed)], "Pools #2", CreatedAt: Drawn, UpdatedAt: Drawn);
        _draws.Setup(d => d.GetDraw(_match.Id, It.IsAny<CancellationToken>())).ReturnsAsync(() => _match);
        _draws.Setup(d => d.GetOwner(_match.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DrawOwner(_match.Slug, null, _tournament));
        _draws.Setup(d => d.DrawMatch(_tournament, It.IsAny<OpenDraw>(), It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(() => _match);
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(_user);
        ItIs(Drawn.AddHours(1));
        _saga = new MatchSaga(_draws.Object, _mediator.Object, _currentUser.Object, _clock.Object);
    }

    [Theory]
    [InlineData(TournamentRole.HeadTournamentOrganizer, true, true)]
    [InlineData(TournamentRole.TournamentOrganizer, true, true)]
    [InlineData(TournamentRole.Assistant, true, false)]
    [InlineData(null, false, false)]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-016")]
    [Trait("Verifies", "RAND-012")]
    public async Task EachRoleMayDoWhatTheTableSaysHoweverItIsAskedFor(TournamentRole? role, bool operates, bool deletes)
    {
        Holds(role);

        await Allowed(operates, NoRole, new DrawMatchCommand(_tournament, ADraw(3), "Pools"));
        await Allowed(operates, NoRole, new KeepMatchCommand(_match.Id, ADraw(3)));
        await Allowed(operates, NoRole, new EditMatchCommand(_match.Id, "Finals", null));
        await Allowed(operates, NoRole, new EndMatchCommand(_match.Id));
        await Allowed(operates, NoRole, new RestoreMatchCommand(_match.Id));
        await Allowed(deletes, operates ? NoOrganizer : NoRole, new DeleteMatchCommand(_match.Id));
        await Allowed(deletes, NoOrganizer, new PutBackMatchCommand(_match));

        Assert.Equal((operates ? 5 : 0) + (deletes ? 2 : 0), _draws.Invocations.Count(call => !call.Method.Name.StartsWith("Get")));
        _mediator.Verify(m => m.Publish(new DrawUpdatedEvent(_match.Id, _match.Slug, _tournament), It.IsAny<CancellationToken>()),
            Times.Exactly((operates ? 5 : 0) + (deletes ? 2 : 0)));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-002")]
    public async Task TheMaintainerMayDoAllOfItAndAVisitorNothing()
    {
        Holds(null);
        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);
        await _saga.Handle(new DrawMatchCommand(_tournament, ADraw(3), "Pools"), default);
        await _saga.Handle(new DeleteMatchCommand(_match.Id), default);
        await _saga.Handle(new PutBackMatchCommand(_match), default);

        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(false);
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        await Assert.ThrowsAsync<UserNotLoggedInException>(() => _saga.Handle(new EndMatchCommand(_match.Id), default));
        await Assert.ThrowsAsync<UserNotLoggedInException>(() => _saga.Handle(new DeleteMatchCommand(_match.Id), default));
    }

    [Theory]
    [InlineData(59, 0, false, true)]
    [InlineData(60, 0, false, false)]
    [InlineData(30, 1, false, false)]
    [InlineData(30, 0, true, false)]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-004")]
    public async Task AnAssistantTakesBackOnlyWhatHasJustBeenDrawnAndNothingChangedIn(int seconds, int changedAfter,
        bool isEnded, bool isAllowed)
    {
        Holds(TournamentRole.Assistant);
        _match = _match with { UpdatedAt = Drawn.AddSeconds(changedAfter), DoneAt = isEnded ? Drawn.AddSeconds(9) : null };
        ItIs(Drawn.AddSeconds(seconds));

        await Allowed(isAllowed, NoOrganizer, new DeleteMatchCommand(_match.Id));

        _draws.Verify(d => d.DeleteDraw(_match.Id, It.IsAny<CancellationToken>()), Times.Exactly(isAllowed ? 1 : 0));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-023")]
    public async Task APresetIsDealtForWhoeverPressesItAndNamesTheMatch()
    {
        Holds(TournamentRole.Assistant);
        var (preset, dealt) = (ADraw(0), ADraw(2));
        _mediator.Setup(m => m.Send(new DealDrawQuery(preset), It.IsAny<CancellationToken>())).ReturnsAsync(dealt);

        Assert.Equal(_match, await _saga.Handle(new DrawMatchCommand(_tournament, preset, " Pools ", "  Pool A "), default));

        _draws.Verify(d => d.DrawMatch(_tournament, dealt, "Pools #", "Pool A", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    public async Task APresetNothingFitsMakesNoMatch()
    {
        Holds(TournamentRole.Assistant);
        _mediator.Setup(m => m.Send(It.IsAny<DealDrawQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(ADraw(0));

        await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new DrawMatchCommand(_tournament, ADraw(0), "Finals"), default));

        _draws.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "TDRAW-008")]
    [Trait("Verifies", "TDRAW-023")]
    public async Task ANameIsKeptWithoutTheSpacesAroundItAndABlankOneIsRefused()
    {
        Holds(TournamentRole.Assistant);

        await _saga.Handle(new EditMatchCommand(_match.Id, "  Grand Final  ", "  "), default);
        await _saga.Handle(new EditMatchCommand(_match.Id, new string('n', 101), new string('w', 251)), default);
        var refused = await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new EditMatchCommand(_match.Id, "  ", "Pool A"), default));

        Assert.Equal("Give it a name.", refused.Message);
        _draws.Verify(d => d.EditMatch(_match.Id, "Grand Final", null, It.IsAny<CancellationToken>()), Times.Once);
        _draws.Verify(d => d.EditMatch(_match.Id, new string('n', 100), new string('w', 250), It.IsAny<CancellationToken>()), Times.Once);
        _draws.Verify(d => d.EditMatch(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-016")]
    public async Task AMatchThatIsGoneIsRefusedAndSoIsADrawThatIsNoMatch()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        var own = Guid.NewGuid();
        _draws.Setup(d => d.GetOwner(own, It.IsAny<CancellationToken>())).ReturnsAsync(new DrawOwner(Guid.NewGuid(), _user.Id, null));
        _draws.Setup(d => d.GetDraw(own, It.IsAny<CancellationToken>())).ReturnsAsync(_match with { Id = own, TournamentId = null });

        foreach (var draw in new[] { Guid.NewGuid(), own })
        {
            Assert.Equal("This draw no longer exists.", (await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new EndMatchCommand(draw), default))).Message);
            Assert.Equal("This draw no longer exists.", (await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new DeleteMatchCommand(draw), default))).Message);
        }

        Assert.DoesNotContain(_draws.Invocations, call => !call.Method.Name.StartsWith("Get"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-012")]
    public void NoChangeWaitsForWhoeverHasThePageOpen()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        _mediator.Setup(m => m.Publish(It.IsAny<DrawUpdatedEvent>(), It.IsAny<CancellationToken>())).Returns(new TaskCompletionSource().Task);

        Assert.True(_saga.Handle(new DrawMatchCommand(_tournament, ADraw(3), "Pools"), default).IsCompletedSuccessfully);
        Assert.True(_saga.Handle(new KeepMatchCommand(_match.Id, ADraw(3)), default).IsCompletedSuccessfully);
        Assert.True(_saga.Handle(new DeleteMatchCommand(_match.Id), default).IsCompletedSuccessfully);
    }

    private static OpenDraw ADraw(int cards)
    {
        return new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, 3, "level = S20")]),
            Enumerable.Range(0, cards).Select(_ => new OpenCard(Guid.NewGuid(), Guid.NewGuid())).ToArray());
    }

    private void Holds(TournamentRole? role)
    {
        _mediator.Setup(m => m.Send(new GetTournamentRolesQuery(_tournament), It.IsAny<CancellationToken>()))
            .ReturnsAsync(role is { } held ? [new UserTournamentRole(_tournament, _user.Id, held)] : []);
    }

    private void ItIs(DateTimeOffset now)
    {
        _clock.SetupGet(c => c.Now).Returns(now);
    }

    private async Task Allowed(bool isAllowed, string refusal, IBaseRequest asked)
    {
        Task Ask()
        {
            return asked switch
            {
                DrawMatchCommand draw => _saga.Handle(draw, default),
                KeepMatchCommand keep => _saga.Handle(keep, default),
                EditMatchCommand edit => _saga.Handle(edit, default),
                EndMatchCommand end => _saga.Handle(end, default),
                RestoreMatchCommand restore => _saga.Handle(restore, default),
                DeleteMatchCommand delete => _saga.Handle(delete, default),
                PutBackMatchCommand back => _saga.Handle(back, default),
                _ => throw new ArgumentOutOfRangeException(nameof(asked))
            };
        }

        if (isAllowed) await Ask();
        else Assert.Equal(refusal, (await Assert.ThrowsAsync<NotAuthorizedException>(Ask)).Message);
    }
}
