using System;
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
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class TournamentPresetSagaTests
{
    private const string Refusal = "User is not authorized to manage this tournament's randomizer settings.";

    private static readonly DrawPlan Plan = DrawPlan.From([DrawBucket.From(1, 5, "level between S20-S22")]);

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IRandomizerRepository> _presets = new();
    private readonly TournamentPresetSaga _saga;
    private readonly Guid _tournament = Guid.NewGuid();
    private readonly User _user = new UserBuilder().Build();

    public TournamentPresetSagaTests()
    {
        _saga = new TournamentPresetSaga(_presets.Object, _mediator.Object, _currentUser.Object);
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(_user);
        Holds(TournamentRole.HeadTournamentOrganizer);
    }

    [Theory]
    [InlineData(TournamentRole.HeadTournamentOrganizer, false, true)]
    [InlineData(TournamentRole.TournamentOrganizer, false, true)]
    [InlineData(null, true, true)]
    [InlineData(TournamentRole.Assistant, false, false)]
    [InlineData(null, false, false)]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "TDRAW-016")]
    public async Task OnlyAnOrganizerAndTheMaintainerChangeAPreset(TournamentRole? role, bool isTheMaintainer, bool isAllowed)
    {
        Holds(role);
        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(isTheMaintainer);
        Func<Task>[] all =
        [
            () => _saga.Handle(new AddTournamentPresetCommand(_tournament, " Pools ", MixEnum.Phoenix2), default),
            () => _saga.Handle(new SaveTournamentPresetCommand(_tournament, "Pools", Plan, MixEnum.Phoenix2), default),
            () => _saga.Handle(new RenameTournamentPresetCommand(_tournament, "Pools", "Finals"), default)
        ];

        foreach (var ask in all)
            if (isAllowed) await ask();
            else Assert.Equal(Refusal, (await Assert.ThrowsAsync<NotAuthorizedException>(ask)).Message);

        var times = isAllowed ? Times.Once() : Times.Never();
        _presets.Verify(p => p.AddTournamentPreset(_tournament, "Pools", MixEnum.Phoenix2, null, It.IsAny<CancellationToken>()), times);
        _presets.Verify(p => p.SaveTournamentPreset(_tournament, "Pools", Plan, MixEnum.Phoenix2, It.IsAny<CancellationToken>()), times);
        _presets.Verify(p => p.RenameTournamentPreset(_tournament, "Pools", "Finals", It.IsAny<CancellationToken>()), times);
        _presets.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task AVisitorChangesNone()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        await Assert.ThrowsAsync<UserNotLoggedInException>(() =>
            _saga.Handle(new SaveTournamentPresetCommand(_tournament, "Pools", Plan, MixEnum.Phoenix2), default));

        _presets.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task ANameHasAHundredLettersAtMost()
    {
        var (longest, tooLong) = (new string('n', 100), new string('n', 101));
        await _saga.Handle(new AddTournamentPresetCommand(_tournament, longest, MixEnum.Phoenix2, Plan), default);

        await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new AddTournamentPresetCommand(_tournament, tooLong, MixEnum.Phoenix2), default));
        await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new SaveTournamentPresetCommand(_tournament, tooLong, Plan, MixEnum.Phoenix2), default));
        await Assert.ThrowsAsync<RandomizerException>(() => _saga.Handle(new RenameTournamentPresetCommand(_tournament, "Pools", tooLong), default));

        _presets.Verify(p => p.AddTournamentPreset(_tournament, longest, MixEnum.Phoenix2, Plan, It.IsAny<CancellationToken>()), Times.Once);
        _presets.VerifyNoOtherCalls();
    }

    private void Holds(TournamentRole? role)
    {
        _mediator.Setup(m => m.Send(new GetTournamentRolesQuery(_tournament), It.IsAny<CancellationToken>()))
            .ReturnsAsync(role is { } held ? [new UserTournamentRole(_tournament, _user.Id, held)] : []);
    }
}
