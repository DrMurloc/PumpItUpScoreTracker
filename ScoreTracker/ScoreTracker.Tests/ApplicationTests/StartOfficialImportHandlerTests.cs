using System;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class StartOfficialImportHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 27, 12, 0, 0, TimeSpan.Zero);

    private static (StartOfficialImportHandler handler, Mock<IOfficialSiteClient> site, Mock<IMediator> mediator,
        Mock<IBus> bus, Mock<IImportConcurrencyGuard> guard, Guid userId) Build()
    {
        var userId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(userId).Build());
        var site = new Mock<IOfficialSiteClient>();
        var mediator = new Mock<IMediator>();
        var bus = new Mock<IBus>();
        var guard = new Mock<IImportConcurrencyGuard>();
        guard.Setup(g => g.TryBegin(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<bool>())).Returns(ImportSlot.Taken);
        var handler = new StartOfficialImportHandler(site.Object, mediator.Object, bus.Object, currentUser.Object,
            guard.Object, FakeDateTime.At(Now).Object);
        return (handler, site, mediator, bus, guard, userId);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-008")]
    [Trait("Verifies", "IMPORT-014")]
    public async Task TypedCredentialSignsInAndPublishesTheBackgroundImportCarryingTheSid()
    {
        var (handler, site, _, bus, _, userId) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix, "player1", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");

        var result = await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "hunter2"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.Started, result.Outcome);
        bus.Verify(b => b.Publish(It.Is<RunOfficialImportCommand>(m =>
                m.UserId == userId && m.Mix == MixEnum.Phoenix && m.Sid.Reveal() == "sid123" && m.CardId == "card1" &&
                m.Kind == ImportKind.Standard),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartedImportKeepsTheSlotForTheBackgroundJob()
    {
        var (handler, site, _, _, guard, userId) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix, "player1", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");

        await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "hunter2"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        guard.Verify(g => g.End(userId), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    public async Task SecondConcurrentImportReturnsAlreadyRunningAndPublishesNothing()
    {
        var (handler, site, _, bus, guard, _) = Build();
        guard.Setup(g => g.TryBegin(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<bool>())).Returns(ImportSlot.AlreadyRunning);

        var result = await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "hunter2"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.AlreadyRunning, result.Outcome);
        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        site.Verify(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-016")]
    public async Task StoredCredentialThatCannotUnlockReturnsUnlockFailedAndReleasesTheSlot()
    {
        var (handler, _, mediator, bus, guard, userId) = Build();
        var keyId = Guid.NewGuid();
        mediator.Setup(m => m.Send(It.Is<RevealImportCredentialQuery>(q => q.KeyId == keyId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RevealedImportCredential?)null);

        var result = await handler.Handle(new StartOfficialImportCommand(
            new StoredCredentialSource(keyId, "cipher"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.CredentialUnlockFailed, result.Outcome);
        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.End(userId), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-016")]
    public async Task StoredCredentialUnlocksThenSignsInAndPublishes()
    {
        var (handler, site, mediator, bus, _, _) = Build();
        var keyId = Guid.NewGuid();
        mediator.Setup(m => m.Send(It.Is<RevealImportCredentialQuery>(q => q.KeyId == keyId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RevealedImportCredential("player1", "hunter2"));
        site.Setup(s => s.SignIn(MixEnum.Phoenix, "player1", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");

        var result = await handler.Handle(new StartOfficialImportCommand(
            new StoredCredentialSource(keyId, "cipher"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.Started, result.Outcome);
        bus.Verify(b => b.Publish(It.Is<RunOfficialImportCommand>(m => m.Sid.Reveal() == "sid123"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-009")]
    public async Task InvalidCredentialsReturnsInvalidAndReleasesTheSlot()
    {
        var (handler, site, _, bus, guard, userId) = Build();
        site.Setup(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException("no"));

        var result = await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "wrong"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.InvalidCredentials, result.Outcome);
        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.End(userId), Times.Once);
    }

    private static StartOfficialImportCommand ThatChecksTheLogin => new(new TypedCredentialSource("player1", "wrong"),
        MixEnum.Phoenix2, "card1", "TAG", false, ChecksLogin: true);

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ALoginThatOnlyTheAccountPageTurnsAwayStartsNothingWhenItIsChecked()
    {
        var (handler, site, _, bus, guard, userId) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix2, "player1", "wrong", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");
        site.Setup(s => s.GetGameCards(MixEnum.Phoenix2, "sid123", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException("no"));

        var result = await handler.Handle(ThatChecksTheLogin, CancellationToken.None);

        Assert.Equal(ImportStartOutcome.InvalidCredentials, result.Outcome);
        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.End(userId), Times.Once);
    }

    public static TheoryData<Exception?> WhatTheAccountPageSaysToALoginThatWasTaken()
    {
        return new TheoryData<Exception?>
        {
            null,
            new NoGameAccountAssociatedException(),
            new InvalidCredentialException("no title list", new NoGameAccountAssociatedException())
        };
    }

    [Theory]
    [MemberData(nameof(WhatTheAccountPageSaysToALoginThatWasTaken))]
    [Trait("Verifies", "MENUIMP-009")]
    public async Task ALoginThatWasTakenStartsWhenItIsCheckedWithOrWithoutAGameProfile(Exception? noProfile)
    {
        var (handler, site, _, bus, _, _) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix2, "player1", "wrong", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");
        if (noProfile != null)
            site.Setup(s => s.GetGameCards(MixEnum.Phoenix2, "sid123", It.IsAny<CancellationToken>()))
                .ThrowsAsync(noProfile);

        var result = await handler.Handle(ThatChecksTheLogin, CancellationToken.None);

        Assert.Equal(ImportStartOutcome.Started, result.Outcome);
        bus.Verify(b => b.Publish(It.Is<RunOfficialImportCommand>(m => m.Sid.Reveal() == "sid123"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task ASiteThatCannotBeAskedIsNoWrongPasswordWhenTheLoginIsChecked()
    {
        var (handler, site, _, bus, guard, userId) = Build();
        site.Setup(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException("no session", new HttpRequestException("503")));

        await Assert.ThrowsAsync<InvalidCredentialException>(() =>
            handler.Handle(ThatChecksTheLogin, CancellationToken.None));

        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.End(userId), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-008")]
    public async Task AnImportThatDoesNotCheckTheLoginAsksTheSiteForNothingMore()
    {
        var (handler, site, _, _, _, _) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix2, "player1", "wrong", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");

        await handler.Handle(ThatChecksTheLogin with { ChecksLogin = false }, CancellationToken.None);

        site.Verify(s => s.GetGameCards(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    public async Task AnImportInsideTheCooldownIsRefusedBeforePiugameIsTouched()
    {
        var (handler, site, _, bus, guard, _) = Build();
        guard.Setup(g => g.TryBegin(It.IsAny<Guid>(), MixEnum.Phoenix2, Now, true))
            .Returns(new ImportSlot(ImportSlotOutcome.CoolingDown, TimeSpan.FromSeconds(130)));

        var result = await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "hunter2"), MixEnum.Phoenix2, "card1", "TAG", false),
            CancellationToken.None);

        Assert.Equal(ImportStartOutcome.CoolingDown, result.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(130), result.RetryAfter);
        site.Verify(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        bus.Verify(b => b.Publish(It.IsAny<RunOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TheStartLeavesTheClockToTheRun()
    {
        var (handler, site, _, _, guard, _) = Build();
        site.Setup(s => s.SignIn(MixEnum.Phoenix, "player1", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");

        await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "hunter2"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        guard.Verify(g => g.TryBegin(It.IsAny<Guid>(), MixEnum.Phoenix, Now, true), Times.Once);
        guard.Verify(g => g.Started(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>()),
            Times.Never);
    }

    [Fact]
    public async Task AMistypedPasswordStartsNoCooldown()
    {
        var (handler, site, _, _, guard, _) = Build();
        site.Setup(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException("no"));

        await handler.Handle(new StartOfficialImportCommand(
            new TypedCredentialSource("player1", "wrong"), MixEnum.Phoenix, "card1", "TAG", false),
            CancellationToken.None);

        guard.Verify(g => g.Started(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>()),
            Times.Never);
    }
}
