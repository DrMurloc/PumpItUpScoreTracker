using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DisconnectExternalProviderHandlerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IBus> _bus = new();
    private readonly DisconnectExternalProviderHandler _handler;

    public DisconnectExternalProviderHandlerTests()
    {
        _currentUser.Setup(c => c.User).Returns(new UserBuilder().WithId(_userId).Build());
        _handler = new DisconnectExternalProviderHandler(_currentUser.Object, _users.Object, _bus.Object);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-011")]
    public async Task RemovesEveryAliasRowOfTheProvider()
    {
        _users.Setup(u => u.GetExternalLogins(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ExternalLoginRecord("Discord", "discord-id"),
                new ExternalLoginRecord("PiuGame", "mbid:someone"),
                new ExternalLoginRecord("PiuGame", "card:123")
            });

        await _handler.Handle(new DisconnectExternalProviderCommand("PiuGame"), CancellationToken.None);

        _users.Verify(u => u.RemoveExternalLogin(_userId, "PiuGame", "mbid:someone", It.IsAny<CancellationToken>()),
            Times.Once);
        _users.Verify(u => u.RemoveExternalLogin(_userId, "PiuGame", "card:123", It.IsAny<CancellationToken>()),
            Times.Once);
        _users.Verify(u => u.RemoveExternalLogin(_userId, "Discord", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-010")]
    public async Task ThrowsWhenDisconnectingTheOnlyProviderEvenAcrossMultipleAliasRows()
    {
        _users.Setup(u => u.GetExternalLogins(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ExternalLoginRecord("PiuGame", "mbid:someone"),
                new ExternalLoginRecord("PiuGame", "card:123")
            });

        await Assert.ThrowsAsync<CannotRemoveLastExternalLoginException>(() =>
            _handler.Handle(new DisconnectExternalProviderCommand("PiuGame"), CancellationToken.None));

        _users.Verify(
            u => u.RemoveExternalLogin(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-011")]
    public async Task IgnoresProvidersNotOnTheAccount()
    {
        _users.Setup(u => u.GetExternalLogins(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ExternalLoginRecord("Discord", "discord-id") });

        await _handler.Handle(new DisconnectExternalProviderCommand("Google"), CancellationToken.None);

        _users.Verify(
            u => u.RemoveExternalLogin(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-011")]
    public async Task MatchesProviderNamesCaseInsensitively()
    {
        _users.Setup(u => u.GetExternalLogins(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ExternalLoginRecord("Discord", "discord-id"),
                new ExternalLoginRecord("Google", "google-id")
            });

        await _handler.Handle(new DisconnectExternalProviderCommand("discord"), CancellationToken.None);

        _users.Verify(u => u.RemoveExternalLogin(_userId, "Discord", "discord-id", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-010")]
    public async Task TwoTabsThatEachDisconnectAnotherMethodAtOnceLeaveOne()
    {
        var held = new List<ExternalLoginRecord> { new("Discord", "discord-id"), new("Google", "google-id") };
        _users.Setup(u => u.GetExternalLogins(_userId, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            var read = held.ToArray();
            await Task.Delay(20);
            return read;
        });
        _users.Setup(u => u.RemoveExternalLogin(_userId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(async (Guid _, string provider, string _, CancellationToken _) =>
        {
            await Task.Delay(20);
            held.RemoveAll(login => login.LoginProviderName == provider);
        });

        var tabs = new[] { "Discord", "Google" }.Select(provider => Record.ExceptionAsync(() => new DisconnectExternalProviderHandler(_currentUser.Object, _users.Object, _bus.Object)
            .Handle(new DisconnectExternalProviderCommand(provider), CancellationToken.None)));
        var answers = await Task.WhenAll(tabs);

        Assert.Single(held);
        Assert.IsType<CannotRemoveLastExternalLoginException>(Assert.Single(answers, answer => answer != null));
    }
}
