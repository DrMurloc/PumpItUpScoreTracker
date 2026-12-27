using System;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Application.Commands;
using ScoreTracker.Identity.Application;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class UpdateUserHandlerTests
{
    [Fact]
    [Trait("Verifies", "AVATAR-012")]
    public async Task EditingTheProfileKeepsAPinnedAvatarAndWhatTheImporterLastSaw()
    {
        var pinned = new Uri("https://piuimages.arroweclip.se/avatars/p2/pinned.png");
        var imported = new Uri("https://piuimages.arroweclip.se/avatars/p2/imported.png");
        var existingUser = new UserBuilder()
            .WithName("Original")
            .WithCountry("US")
            .WithPinnedAvatar(pinned)
            .WithImportedProfileImage(imported)
            .Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(existingUser.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existingUser);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(existingUser);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(Name.From("Original"), true, Name.From("CA")),
            CancellationToken.None);

        users.Verify(u => u.SaveUser(It.Is<User>(saved =>
                saved.AvatarIsPinned
                && saved.ProfileImage == pinned
                && saved.ImportedProfileImage == imported
                && saved.Country == Name.From("CA")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-006")]
    public async Task SavesNewUserAndPublishesUpdatedEvent()
    {
        var existingUser = new UserBuilder()
            .WithName("Original")
            .WithGameTag("GAMETAG")
            .WithCountry("US")
            .Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(existingUser.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existingUser);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(existingUser);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(Name.From("NewName"), false, Name.From("CA")),
            CancellationToken.None);

        users.Verify(u => u.SaveUser(
            It.Is<User>(saved => saved.Id == existingUser.Id
                                 && saved.Name == Name.From("NewName")
                                 && saved.IsPublic == false
                                 && saved.Country == Name.From("CA")
                                 && saved.GameTag == existingUser.GameTag),
            It.IsAny<CancellationToken>()), Times.Once);

        bus.Verify(b => b.Publish(It.Is<UserUpdatedEvent>(e => e.UserId == existingUser.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-006")]
    public async Task PublishesTheSavedFlagsRatherThanTheStaleClaimsSnapshot()
    {
        var signedIn = new UserBuilder().WithIsPublic(false).WithCountry("US").Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(signedIn.Id, It.IsAny<CancellationToken>())).ReturnsAsync(signedIn);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(signedIn);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(signedIn.Name, true, Name.From("CA")), CancellationToken.None);

        bus.Verify(b => b.Publish(
            It.Is<UserUpdatedEvent>(e => e.UserId == signedIn.Id && e.IsPublic && e.Country == "CA"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-005")]
    [Trait("Verifies", "ACCOUNT-006")]
    public async Task PublishesClearedCountryWhenTheProfileDropsIt()
    {
        var signedIn = new UserBuilder().WithIsPublic(true).WithCountry("US").Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(signedIn.Id, It.IsAny<CancellationToken>())).ReturnsAsync(signedIn);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(signedIn);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(signedIn.Name, false, null), CancellationToken.None);

        bus.Verify(b => b.Publish(
            It.Is<UserUpdatedEvent>(e => !e.IsPublic && e.Country == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static async Task<(User Saved, UserUpdatedEvent Announced)> Save(User account, UpdateUserCommand command)
    {
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(account);
        User? saved = null;
        users.Setup(u => u.SaveUser(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback((User user, CancellationToken _) => saved = user);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(account with { State = null });
        var bus = new Mock<IBus>();
        UserUpdatedEvent? announced = null;
        bus.Setup(b => b.Publish(It.IsAny<UserUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Callback((UserUpdatedEvent e, CancellationToken _) => announced = e);

        await new UpdateUserHandler(users.Object, currentUser.Object, bus.Object).Handle(command, CancellationToken.None);

        return (saved!, announced!);
    }

    [Theory]
    [InlineData("OR")]
    [InlineData(null)]
    [Trait("Verifies", "ACCOUNT-006")]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task APickedStateIsSavedAndAnnouncedWithWhereTheAccountWasBefore(string? picked)
    {
        var account = new UserBuilder().FromState("TX").Build();

        var (saved, announced) = await Save(account, new UpdateUserCommand(account.Name, true, account.Country,
            new StatePick(picked == null ? null : UsState.From(picked))));

        Assert.Equal(picked, saved.State?.Code);
        Assert.Equal(new UserUpdatedEvent(account.Id, Places.UnitedStates, true, picked, Places.UnitedStates, "TX"),
            announced);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task ACountryAndItsStateAreSavedInOneStep()
    {
        var account = new UserBuilder().WithCountry("Canada").Build();

        var (saved, announced) = await Save(account, new UpdateUserCommand(account.Name, true, Places.UnitedStates,
            new StatePick(UsState.From("OR"))));

        Assert.Equal((Places.UnitedStates, "OR"), (saved.Country?.ToString(), saved.State?.Code));
        Assert.Equal(new UserUpdatedEvent(account.Id, Places.UnitedStates, true, "OR", "Canada"), announced);
    }

    [Theory]
    [InlineData("Canada")]
    [InlineData(null)]
    [Trait("Verifies", "ACCOUNT-006")]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task AnotherCountryOrNoneTakesTheStateAlong(string? country)
    {
        var account = new UserBuilder().FromState("OR").Build();

        var (saved, announced) = await Save(account, new UpdateUserCommand(account.Name, true, country));

        Assert.Equal((country, null), (saved.Country?.ToString(), saved.State));
        Assert.Equal(new UserUpdatedEvent(account.Id, country, true, null, Places.UnitedStates, "OR"), announced);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task SavingTheNameOrPublicKeepsAStateTheSignInDoesNotKnowOf()
    {
        var account = new UserBuilder().WithName("Original").WithIsPublic(true).FromState("OR").Build();

        var (saved, announced) = await Save(account, new UpdateUserCommand("Renamed", false, account.Country));

        Assert.Equal(account with { Name = "Renamed", IsPublic = false }, saved);
        Assert.Equal("OR", announced.State);
    }

    [Fact]
    public async Task UsesDefaultProfileImageWhenExistingUserHasNone()
    {
        var current = new UserBuilder().Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(current);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(Name.From("Name"), true, Name.From("US")),
            CancellationToken.None);

        users.Verify(u => u.SaveUser(It.Is<User>(saved => saved.ProfileImage != null), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-004")]
    public async Task LockedUserCannotChangeName()
    {
        var actor = new UserBuilder().Build();
        var existing = new User(actor.Id, Name.From("locked-name"), true, null,
            new Uri("https://example.invalid/avatar.png"), null, true);
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(actor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(actor);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);

        await Assert.ThrowsAsync<ContentLockedException>(() =>
            handler.Handle(new UpdateUserCommand(Name.From("attempted-rename"), true, null), CancellationToken.None));

        users.Verify(u => u.SaveUser(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-004")]
    public async Task LockedUserCanStillUpdateOtherSettings()
    {
        var actor = new UserBuilder().Build();
        var lockedName = Name.From("locked-name");
        var existing = new User(actor.Id, lockedName, false, null,
            new Uri("https://example.invalid/avatar.png"), null, true);
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(actor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(actor);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(lockedName, true, Name.From("USA")), CancellationToken.None);

        users.Verify(u => u.SaveUser(
            It.Is<User>(saved =>
                saved.Name == lockedName &&
                saved.IsPublic &&
                saved.Country == Name.From("USA") &&
                saved.IsContentLocked),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PreservesContentLockFlagThroughUpdate()
    {
        var actor = new UserBuilder().Build();
        var existing = new UserBuilder().WithId(actor.Id).WithName("kept").Build();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(actor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(actor);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(Name.From("renamed"), true, null), CancellationToken.None);

        users.Verify(u => u.SaveUser(
            It.Is<User>(saved => saved.Name == Name.From("renamed") && !saved.IsContentLocked),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SelfUpdateDoesNotBumpClaimsInvalidatedAt()
    {
        var actor = new UserBuilder().Build();
        var stamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var existing = new User(actor.Id, Name.From("name"), true, null,
            new Uri("https://example.invalid/avatar.png"), null, false, stamp);
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUser(actor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(actor);
        var bus = new Mock<IBus>();

        var handler = new UpdateUserHandler(users.Object, currentUser.Object, bus.Object);
        await handler.Handle(new UpdateUserCommand(Name.From("name"), false, null), CancellationToken.None);

        users.Verify(u => u.SaveUser(
            It.Is<User>(saved => saved.ClaimsInvalidatedAt == stamp),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
