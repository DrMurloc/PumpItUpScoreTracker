using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PresetSagaTests
{
    private static readonly DrawPlan Plan = DrawPlan.From([DrawBucket.From(1, 5, "level between S20-S22")]);

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IRandomizerRepository> _presets = new();
    private readonly PresetSaga _saga;
    private readonly User _user = new UserBuilder().Build();

    public PresetSagaTests()
    {
        _saga = new PresetSaga(_presets.Object, _currentUser.Object);
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(_user);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "PRESET-002")]
    public async Task APresetBelongsToWhoeverSavesItAndSaysWhetherItWasThere(bool wasThere)
    {
        _presets.Setup(p => p.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(wasThere);

        Assert.Equal(wasThere, await _saga.Handle(new SavePresetCommand(" Finals ", Plan, MixEnum.Phoenix2), CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "PRESET-009")]
    public async Task ACopyGoesToWhoeverAsksForItAndNothingComesOfALinkNobodyHas(bool isThere)
    {
        var link = Guid.NewGuid();
        _presets.Setup(p => p.CopyPreset(_user.Id, link, It.IsAny<CancellationToken>())).ReturnsAsync(isThere);

        Assert.Equal(isThere, await _saga.Handle(new CopyPresetCommand(link), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    public async Task AVisitorSavesNone()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        await Assert.ThrowsAsync<UserNotLoggedInException>(() =>
            _saga.Handle(new SavePresetCommand("Finals", Plan, MixEnum.Phoenix2), CancellationToken.None));
        await Assert.ThrowsAsync<UserNotLoggedInException>(() =>
            _saga.Handle(new CopyPresetCommand(Guid.NewGuid()), CancellationToken.None));

        _presets.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    public async Task ANameHasAHundredLettersAtMost()
    {
        await _saga.Handle(new SavePresetCommand(new string('n', 100), Plan, MixEnum.Phoenix2), CancellationToken.None);

        await Assert.ThrowsAsync<RandomizerException>(() =>
            _saga.Handle(new SavePresetCommand(new string('n', 101), Plan, MixEnum.Phoenix2), CancellationToken.None));

        _presets.Verify(p => p.SavePreset(_user.Id, It.IsAny<Name>(), Plan, MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }
}
