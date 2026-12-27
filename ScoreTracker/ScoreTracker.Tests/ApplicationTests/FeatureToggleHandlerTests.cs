using System;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class FeatureToggleHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 18, 0, 0, TimeSpan.Zero);

    private readonly Mock<IFeatureToggleRepository> _toggles = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IBus> _bus = new();

    private FeatureToggleHandler Handler()
    {
        return new FeatureToggleHandler(_toggles.Object, _currentUser.Object, FakeDateTime.At(Now).Object, _bus.Object);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public async Task TheOwnerFlipsAToggleAndTheTimeIsKeptAndWhoeverWaitsForItIsTold()
    {
        var saved = false;
        _toggles.Setup(t => t.SetState(It.IsAny<FeatureToggle>(), It.IsAny<FeatureState>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>())).Callback(() => saved = true);
        _bus.Setup(b => b.Publish(It.IsAny<FeatureStateSetEvent>(), It.IsAny<CancellationToken>()))
            .Callback(() => Assert.True(saved));
        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);

        await Handler().Handle(new SetFeatureStateCommand(FeatureToggle.Seasons, FeatureState.Live),
            CancellationToken.None);

        _toggles.Verify(t => t.SetState(FeatureToggle.Seasons, FeatureState.Live, Now, It.IsAny<CancellationToken>()),
            Times.Once);
        _bus.Verify(b => b.Publish(new FeatureStateSetEvent(FeatureToggle.Seasons), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public async Task AnyoneElseIsRefusedAndNothingChanges()
    {
        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(false);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => Handler()
            .Handle(new SetFeatureStateCommand(FeatureToggle.Seasons, FeatureState.Live), CancellationToken.None));

        _toggles.Verify(t => t.SetState(It.IsAny<FeatureToggle>(), It.IsAny<FeatureState>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        _bus.Verify(b => b.Publish(It.IsAny<FeatureStateSetEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
