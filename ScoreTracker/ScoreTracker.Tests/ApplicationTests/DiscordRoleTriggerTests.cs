using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DiscordRoleTriggerTests
{
    private static readonly Guid CommunityId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid UserId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly Mock<IDiscordRoleService> _roles = new();

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task ATriggerForOneMemberSettlesOnlyThatMember()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ReconcileDiscordRolesCommand(CommunityId, UserId)));

        _roles.Verify(r => r.ReconcileOne(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
        _roles.Verify(r => r.ReconcileCommunity(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task ATriggerWithNoMemberSettlesTheWholeCommunity()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ReconcileDiscordRolesCommand(CommunityId)));

        _roles.Verify(r => r.ReconcileCommunity(CommunityId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task ADiscordFailureDoesNotEscapeTheConsumer()
    {
        _roles.Setup(r => r.ReconcileOne(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("discord is down"));
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ReconcileDiscordRolesCommand(CommunityId, UserId)));
    }

    [Fact]
    [Trait("Verifies", "PURGE-006")]
    public async Task PurgingTakesTheRolesBackBeforeItDeletesTheRowThatNamesThem()
    {
        var order = new List<string>();
        var purge = new Mock<IAccountPurgeRepository>();
        _roles.Setup(r => r.RemoveAllForUser(UserId, It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("roles")).Returns(Task.CompletedTask);
        purge.Setup(p => p.DeleteAllForUser(UserId, It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("rows")).Returns(Task.CompletedTask);

        var consumer = new AccountPurgeConsumer(purge.Object, _roles.Object,
            NullLogger<AccountPurgeConsumer>.Instance);
        await consumer.Consume(Message(new AccountPurgeStartedEvent(UserId)));

        Assert.Equal(new[] { "roles", "rows" }, order);
    }

    [Fact]
    [Trait("Verifies", "PURGE-006")]
    public async Task APurgeStillDeletesTheDataWhenDiscordIsUnreachable()
    {
        var purge = new Mock<IAccountPurgeRepository>();
        _roles.Setup(r => r.RemoveAllForUser(UserId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("discord is down"));

        var consumer = new AccountPurgeConsumer(purge.Object, _roles.Object,
            NullLogger<AccountPurgeConsumer>.Instance);
        await consumer.Consume(Message(new AccountPurgeStartedEvent(UserId)));

        purge.Verify(p => p.DeleteAllForUser(UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task EarningAPhoenix2TitleSettlesEveryCommunityThePlayerIsIn()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new PlayerTitlesChangedEvent(UserId, MixEnum.Phoenix2)));

        _roles.Verify(r => r.ReconcileUserEverywhere(UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "ROLES-014")]
    public async Task ATitleOnAnotherMixIsIgnored(MixEnum mix)
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new PlayerTitlesChangedEvent(UserId, mix)));

        _roles.Verify(r => r.ReconcileUserEverywhere(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task SomebodyJoiningAServerIsSettledThere()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ReconcileGuildMemberCommand(900, 42)));

        _roles.Verify(r => r.ReconcileGuildMember(900, 42, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task AFailureSettlingANewArrivalDoesNotEscape()
    {
        _roles.Setup(r => r.ReconcileGuildMember(It.IsAny<ulong>(), It.IsAny<ulong>(),
            It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException("discord is down"));
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ReconcileGuildMemberCommand(900, 42)));
    }

    [Fact]
    [Trait("Verifies", "ROLES-015")]
    public async Task TheSweepSettlesEveryConfiguredCommunity()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new SweepDiscordRolesCommand()));

        _roles.Verify(r => r.SweepAll(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task ASweepThatGivesUpHasCrashed()
    {
        _roles.Setup(r => r.SweepAll(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => consumer.Consume(Message(new SweepDiscordRolesCommand())));
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task LinkingDiscordSettlesTheAccountAtOnce()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ExternalLoginAddedEvent(UserId, "Discord")));

        _roles.Verify(r => r.ReconcileUserEverywhere(UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task LinkingAnotherProviderIsIgnored()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ExternalLoginAddedEvent(UserId, "Google")));

        _roles.Verify(r => r.ReconcileUserEverywhere(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task UnlinkingDiscordSettlesTheAccountAtOnce()
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ExternalLoginRemovedEvent(UserId, "Discord")));

        _roles.Verify(r => r.ReconcileUserEverywhere(UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("PiuGame")]
    [Trait("Verifies", "ROLES-014")]
    public async Task UnlinkingAnotherProviderIsIgnored(string provider)
    {
        var consumer = new DiscordRoleConsumer(_roles.Object, NullLogger<DiscordRoleConsumer>.Instance);

        await consumer.Consume(Message(new ExternalLoginRemovedEvent(UserId, provider)));

        _roles.Verify(r => r.ReconcileUserEverywhere(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-007")]
    public async Task MappingATitleHandsTheRoleOutImmediately()
    {
        var communities = new Mock<ICommunityRepository>();
        var roleRepo = new Mock<IDiscordRoleRepository>();
        var bot = new Mock<IBotClient>();
        var titles = new Mock<ITitleRepository>();
        var users = new Mock<IUserReader>();
        var bus = new Mock<IBus>();
        var currentUser = new Mock<ICurrentUserAccessor>();

        var name = Name.From("Arrow Eclipse");
        currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(UserId).Build());
        communities.Setup(c => c.GetCommunityId(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommunityId);
        communities.Setup(c => c.GetCommunityByName(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(name, UserId, CommunityPrivacyType.Public,
                new[] { new CommunityMember(UserId, CommunityRole.Creator, CommunityPermission.All, null, null) },
                Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false,
                CommunityPermission.None, null));
        roleRepo.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityTitleRoleRecord>());
        roleRepo.Setup(r => r.GetServer(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommunityDiscordServerRecord(CommunityId, 900, "Arrow Eclipse",
                DateTimeOffset.UnixEpoch));
        bot.Setup(b => b.GetGuildRoles(900, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new BotGuildRole(1, "@Bronze", null, null) });

        var saga = new DiscordRoleAdminSaga(roleRepo.Object, communities.Object, bot.Object,
            currentUser.Object, _roles.Object, titles.Object, users.Object, bus.Object,
            ACommunityMap.FinderOver(communities, currentUser));

        await saga.Handle(new SetCommunityTitleRoleCommand(name, "[P.B] BRONZE", 1),
            CancellationToken.None);

        _roles.Verify(r => r.ReconcileCommunity(CommunityId, It.IsAny<CancellationToken>(),
            It.IsAny<IProgress<DiscordRoleProgress>?>()), Times.Once);
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
