using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class CommunitySagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "CARD-005")]
    public async Task HardmodeTakesThreeStatsLinesBesideTheThreePumbilityOnes()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenHardmodeOn(userId);
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 950000);
        var milestones = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.HardmodePumbilityGain, sessionId, Now, 2999.09, 3339.22,
                null, null),
            new PlayerMilestoneRecord(MilestoneKind.HardmodeSinglesPumbilityGain, sessionId, Now, 1995.50,
                2244.10, null, null),
            new PlayerMilestoneRecord(MilestoneKind.HardmodeDoublesPumbilityGain, sessionId, Now, 1003.58,
                1343.72, null, null)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, sessionId, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("💀 **Hardmode** 2,999 → **3,339** (+340)")
                && t.Markdown.Contains("💀 **Hardmode (S)** 1,996 → **2,244** (+249)")
                && t.Markdown.Contains("💀 **Hardmode (D)** 1,004 → **1,344** (+340)"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-012")]
    public async Task TheSkullRidesTheScoreRowBesideTheCrown()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenHardmodeOn(userId);
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 991204);

        var change = new ScoreHighlightsCapturedEvent.HighlightedChange(chart.Id, true, null, 991204,
            "UltimateGame", false,
            HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50,
            new HighlightDetail(PumbilityRank: 31, HardmodeRank: 4));

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId,
            MixEnum.Phoenix2, sessionId, new[] { change })));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotSection>().Any(s =>
                s.Markdown.Contains("👑 #31 in your PUMBILITY")
                && s.Markdown.Contains("💀 #4 in your Hardmode"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-015")]
    [Trait("Verifies", "CARD-018")]
    public async Task WithHardmodeOffTheCardAnnouncesNoHardmode()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 991204);
        var change = new ScoreHighlightsCapturedEvent.HighlightedChange(chart.Id, true, null, 991204,
            "UltimateGame", false, HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50,
            new HighlightDetail(PumbilityRank: 31, HardmodeRank: 4));

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId, MixEnum.Phoenix2,
            Guid.NewGuid(), new[] { change }, TheOwnersSession())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => AllMarkdown(msgs.Single()).Contains("👑 #31 in your PUMBILITY")
                                                       && AllMarkdown(msgs.Single()).Contains("📈 **PUMBILITY** 17,738")
                                                       && !AllMarkdown(msgs.Single()).Contains("💀")),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-015")]
    [Trait("Verifies", "CARD-018")]
    public async Task WithHardmodeOffASkullOnlyScoreDoesNotTakeAnArtRow()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(0, 5)
            .Select(i => new ChartBuilder().WithType(ChartType.Single).WithLevel(22).WithSongName($"Staple {i}").Build())
            .Append(new ChartBuilder().WithType(ChartType.Single).WithLevel(14).WithSongName("Skull Only").Build())
            .ToArray();
        var off = new HandlerContext();
        var on = new HandlerContext();
        foreach (var ctx in new[] { off, on })
        {
            ctx.GivenUser(userId, name: "drmurloc");
            ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
            ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, charts, score: 980000);
        }

        on.GivenHardmodeOn(userId);
        var e = ScoreHighlightsCapturedEvent.Create(Now, userId, MixEnum.Phoenix2, Guid.NewGuid(),
            charts.Select(c => new ScoreHighlightsCapturedEvent.HighlightedChange(c.Id, true, null, 980000,
                "MarvelousGame", false,
                c.Level == 14 ? HighlightFlags.HardmodeTop50 : HighlightFlags.None,
                c.Level == 14 ? new HighlightDetail(HardmodeRank: 3) : null)).ToArray());

        await off.Saga.Consume(BuildContext(e));
        await on.Saga.Consume(BuildContext(e));

        off.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => !msgs.Single().Blocks.OfType<RichBotSection>()
                .Any(s => s.Markdown.Contains("Skull Only"))),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
        on.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotSection>()
                .Any(s => s.Markdown.Contains("Skull Only") && s.Markdown.Contains("💀 #3 in your Hardmode"))),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-005")]
    [Trait("Verifies", "CARD-006")]
    public async Task EveryHardmodeRungCrossedGetsALineAndEachPoolItsProgress()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenHardmodeOn(userId);
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 980993);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, Guid.NewGuid(),
            TheOwnersSession(), (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                AllMarkdown(msgs.Single()).Contains("💀 **Hardmode** 3,339 → **11,132**")
                && !AllMarkdown(msgs.Single()).Contains("🆙")
                && AllMarkdown(msgs.Single()).Contains("💀 **[P.B] BRONZE** reached on Hardmode")
                && AllMarkdown(msgs.Single()).Contains("💀 **[S] INTERMEDIATE LV.1** reached on Hardmode")
                && AllMarkdown(msgs.Single()).Contains("💀 **[S] INTERMEDIATE LV.5** reached on Hardmode")
                && !AllMarkdown(msgs.Single()).Contains("[D] INTERMEDIATE LV.1** reached")
                && AllMarkdown(msgs.Single()).Contains("💀 Hardmode [P.B] SILVER 0% → **45%**")
                && AllMarkdown(msgs.Single()).Contains("💀 Hardmode [S] INTERMEDIATE LV.6 0% → **10%**")
                && AllMarkdown(msgs.Single()).Contains("💀 Hardmode [D] INTERMEDIATE LV.1 26% → **40%**")),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-005")]
    public async Task AHardmodeLevelCrossingInsideAGemRidesTheCombinedLine()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenHardmodeOn(userId);
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 980993);
        var milestones = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.HardmodePumbilityGain, null, Now, 10420, 11131.72, null, null)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, Guid.NewGuid(), milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => AllMarkdown(msgs.Single())
                .Contains("💀 **Hardmode** 10,420 → **11,132** (+712) · 🆙 **BRONZE LV.1 → LV.3**")),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-015")]
    [Trait("Verifies", "CARD-018")]
    public async Task AFailedSettingsReadAnnouncesNoHardmodeAndStillSendsTheCard()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "drmurloc");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 980993);
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("settings unavailable"));

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, Guid.NewGuid(),
            TheOwnersSession(), (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => AllMarkdown(msgs.Single()).Contains("📈 **PUMBILITY** 17,738")
                                                       && !AllMarkdown(msgs.Single()).Contains("💀")),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static PlayerMilestoneRecord[] TheOwnersSession()
    {
        return new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, null, Now, 17738.06, 17764.06, null, null),
            new PlayerMilestoneRecord(MilestoneKind.HardmodePumbilityGain, null, Now, 3339.22, 11131.72, null,
                "25|235"),
            new PlayerMilestoneRecord(MilestoneKind.HardmodeSinglesPumbilityGain, null, Now, 1995.50, 9104.54,
                null, "18|205"),
            new PlayerMilestoneRecord(MilestoneKind.HardmodeDoublesPumbilityGain, null, Now, 1343.72, 2027.18,
                null, "45|166")
        };
    }

    private static string AllMarkdown(RichBotMessage message)
    {
        return string.Join("\n", message.Blocks.OfType<RichBotText>().Select(b => b.Markdown)
            .Concat(message.Blocks.OfType<RichBotSection>().Select(b => b.Markdown)));
    }

    [Fact]
    [Trait("Verifies", "CMTY-005")]
    public async Task CreateCommunityThrowsWhenCommunityNameAlreadyExists()
    {
        var ctx = new HandlerContext();
        var existing = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Acme"),
            It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await Assert.ThrowsAsync<CommunityAlreadyExistsException>(() =>
            ctx.Saga.Handle(new CreateCommunityCommand(Name.From("Acme"), CommunityPrivacyType.Public),
                CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CMTY-005")]
    public async Task CreateCommunitySavesNewCommunityWithCurrentUserAsOwnerAndMember()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);

        await ctx.Saga.Handle(new CreateCommunityCommand(Name.From("Acme"), CommunityPrivacyType.Public),
            CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => (string)comm.Name == "Acme" && comm.OwnerId == userId
                                     && comm.MemberIds.Contains(userId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    public async Task JoinCommunityIsIdempotentForExistingMembers()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { userId }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new JoinCommunityCommand(Name.From("Acme"), null), CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    public async Task JoinCommunityAddsMemberToPublicCommunity()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new JoinCommunityCommand(Name.From("Acme"), null), CancellationToken.None);

        ctx.Communities.Verify(c => c.AddMembership(Name.From("Acme"), userId, It.IsAny<CancellationToken>()),
            Times.Once);
        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    public async Task JoinCommunityThrowsWhenPrivateAndNoInviteCodeProvided()
    {
        var ctx = new HandlerContext();
        var community = new Community(Name.From("Secret"), Guid.NewGuid(), CommunityPrivacyType.Private, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            ctx.Saga.Handle(new JoinCommunityCommand(Name.From("Secret"), InviteCode: null),
                CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    [Trait("Verifies", "MEMBERS-009")]
    public async Task JoinCommunityRejectsABannedUser()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { new CommunityMember(userId, CommunityRole.Banned, CommunityPermission.None, null, null) },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false,
            Community.DefaultAdminPermissionsSeed, null);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            ctx.Saga.Handle(new JoinCommunityCommand(Name.From("Acme"), null), CancellationToken.None));
    }

    [Fact]
    public async Task LeaderboardHidesPrivateProfilesFromViewersOutsideTheCommunity()
    {
        var member = Guid.NewGuid();
        var viewer = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: viewer);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { member }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
        ctx.Communities.Setup(c => c.GetLeaderboard(It.IsAny<MixEnum>(), It.IsAny<Name>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityLeaderboardRecord(Name.From("Hidden"), false,
                    new Uri("https://piu.test/a.png"), member, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1)
            });

        var outside = await ctx.Saga.Handle(new GetCommunityLeaderboardQuery(Name.From("Acme"), MixEnum.Phoenix),
            CancellationToken.None);
        Assert.Empty(outside);

        var insideCtx = new HandlerContext(currentUserId: member);
        insideCtx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
        insideCtx.Communities.Setup(c => c.GetLeaderboard(It.IsAny<MixEnum>(), It.IsAny<Name>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityLeaderboardRecord(Name.From("Hidden"), false,
                    new Uri("https://piu.test/a.png"), member, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1)
            });
        var inside = await insideCtx.Saga.Handle(
            new GetCommunityLeaderboardQuery(Name.From("Acme"), MixEnum.Phoenix), CancellationToken.None);
        Assert.Single(inside);
    }

    [Fact]
    [Trait("Verifies", "CMTY-011")]
    public async Task InvitePreviewReturnsNullForAnUnknownCode()
    {
        var ctx = new HandlerContext();
        ctx.Communities.Setup(c => c.GetCommunityByInviteCode(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name?)null);

        var preview = await ctx.Saga.Handle(new GetCommunityInvitePreviewQuery(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Null(preview);
    }

    [Fact]
    [Trait("Verifies", "CMTY-011")]
    public async Task InvitePreviewReturnsCommunityShapeAndCallerStanding()
    {
        var userId = Guid.NewGuid();
        var code = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.PublicWithCode,
            new[] { Guid.NewGuid(), Guid.NewGuid() }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?> { [code] = null }, false);
        ctx.Communities.Setup(c => c.GetCommunityByInviteCode(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Name.From("Acme"));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        var preview = await ctx.Saga.Handle(new GetCommunityInvitePreviewQuery(code), CancellationToken.None);

        Assert.NotNull(preview);
        Assert.Equal("Acme", (string)preview!.CommunityName);
        Assert.Equal(2, preview.MemberCount);
        Assert.False(preview.IsExpired);
        Assert.False(preview.IsBanned);
        Assert.False(preview.IsAlreadyMember);
    }

    [Fact]
    [Trait("Verifies", "CMTY-010")]
    public async Task InvitePreviewFlagsAnExpiredCodeAndABannedCaller()
    {
        var userId = Guid.NewGuid();
        var code = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Private,
            new[] { new CommunityMember(userId, CommunityRole.Banned, CommunityPermission.None, null, null) },
            Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?> { [code] = new DateOnly(2020, 1, 1) }, false,
            Community.DefaultAdminPermissionsSeed, null);
        ctx.Communities.Setup(c => c.GetCommunityByInviteCode(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Name.From("Acme"));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        var preview = await ctx.Saga.Handle(new GetCommunityInvitePreviewQuery(code), CancellationToken.None);

        Assert.NotNull(preview);
        Assert.True(preview!.IsExpired);
        Assert.True(preview.IsBanned);
    }

    [Fact]
    [Trait("Verifies", "CMTY-008")]
    public async Task LeaveCommunityRemovesMemberFromTheSet()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: userId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { userId }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new LeaveCommunityCommand(Name.From("Acme")), CancellationToken.None);

        ctx.Communities.Verify(c => c.RemoveMembership(Name.From("Acme"), userId, It.IsAny<CancellationToken>()),
            Times.Once);
        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-014")]
    public async Task CreateInviteLinkThrowsWhenCallerIsNotAMember()
    {
        var callerId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: callerId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            ctx.Saga.Handle(new CreateInviteLinkCommand(Name.From("Acme"), ExpirationDate: null),
                CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CMTY-010")]
    [Trait("Verifies", "MEMBERS-014")]
    public async Task CreateInviteLinkPersistsTheCodeForAHolderOfTheInvitePermission()
    {
        var ownerId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: ownerId);
        var community = new Community(Name.From("Acme"), ownerId, CommunityPrivacyType.Public,
            new[] { ownerId }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        var code = await ctx.Saga.Handle(new CreateInviteLinkCommand(Name.From("Acme"), ExpirationDate: null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, code);
        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.InviteCodes.ContainsKey(code)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-003")]
    [Trait("Verifies", "MEMBERS-014")]
    public async Task CreateInviteLinkThrowsForAPlainMemberWithoutThePermission()
    {
        var memberId = Guid.NewGuid();
        var ctx = new HandlerContext(currentUserId: memberId);
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { memberId }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            ctx.Saga.Handle(new CreateInviteLinkCommand(Name.From("Acme"), ExpirationDate: null),
                CancellationToken.None));
    }

    private static HandlerContext ContextOver(Community community, Guid viewer)
    {
        var ctx = new HandlerContext(currentUserId: viewer);
        ctx.Communities.Setup(c => c.GetCommunityByName(community.Name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
        return ctx;
    }

    private static Community InviteOnly(IEnumerable<CommunityMember> members, params Guid[] codes)
    {
        var everyone = members.ToArray();
        var creator = everyone.FirstOrDefault(m => m.Role == CommunityRole.Creator)?.UserId ?? Guid.NewGuid();
        return new Community(Name.From("Acme"), creator, CommunityPrivacyType.Private, everyone,
            new[] { new Community.ChannelConfiguration(42) }, codes.ToDictionary(c => c, _ => (DateOnly?)null), false,
            Community.DefaultAdminPermissionsSeed, null);
    }

    [Theory]
    [InlineData(CommunityRole.Creator, CommunityPermission.All)]
    [InlineData(CommunityRole.Admin, CommunityPermission.ManageInviteLinks)]
    [Trait("Verifies", "CMTY-010")]
    [Trait("Verifies", "MEMBERS-003")]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task AHolderOfTheInvitePermissionRevokesOneLinkAndEverythingElseStays(CommunityRole role,
        CommunityPermission permissions)
    {
        var holder = Guid.NewGuid();
        var joinedByIt = Guid.NewGuid();
        var revoked = Guid.NewGuid();
        var other = Guid.NewGuid();
        var community = InviteOnly(new[]
        {
            new CommunityMember(holder, role, permissions, null, null),
            new CommunityMember(joinedByIt, CommunityRole.Member, CommunityPermission.None, null, null)
        }, revoked, other);
        var ctx = ContextOver(community, holder);

        await ctx.Saga.Handle(new RevokeInviteLinkCommand(community.Name, revoked), CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(community, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new[] { other }, community.InviteCodes.Keys);
        Assert.Contains(joinedByIt, community.MemberIds);
        Assert.Equal(42ul, Assert.Single(community.Channels).ChannelId);
    }

    [Theory]
    [InlineData(CommunityRole.Member, CommunityPermission.None)]
    [InlineData(CommunityRole.Admin, CommunityPermission.All & ~CommunityPermission.ManageInviteLinks)]
    [InlineData(CommunityRole.Banned, CommunityPermission.None)]
    [InlineData(null, CommunityPermission.None)]
    [Trait("Verifies", "MEMBERS-003")]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task RevokingALinkIsRefusedToAnyoneWithoutTheInvitePermission(CommunityRole? role,
        CommunityPermission permissions)
    {
        var viewer = Guid.NewGuid();
        var code = Guid.NewGuid();
        var community = InviteOnly(role is { } held
            ? new[] { new CommunityMember(viewer, held, permissions, null, null) }
            : Array.Empty<CommunityMember>(), code);
        var ctx = ContextOver(community, viewer);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            ctx.Saga.Handle(new RevokeInviteLinkCommand(community.Name, code), CancellationToken.None));

        Assert.Equal(new[] { code }, community.InviteCodes.Keys);
        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task RevokingALinkTheCommunityNoLongerHoldsChangesNothing()
    {
        var creator = Guid.NewGuid();
        var code = Guid.NewGuid();
        var community = InviteOnly(
            new[] { new CommunityMember(creator, CommunityRole.Creator, CommunityPermission.All, null, null) }, code);
        var ctx = ContextOver(community, creator);

        await ctx.Saga.Handle(new RevokeInviteLinkCommand(community.Name, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(new[] { code }, community.InviteCodes.Keys);
        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetMyCommunitiesReturnsPersonalListWhenLoggedInElsePublicList(bool loggedIn)
    {
        var ctx = new HandlerContext(currentUserId: Guid.NewGuid(), isLoggedIn: loggedIn);

        await ctx.Saga.Handle(new GetMyCommunitiesQuery(), CancellationToken.None);

        if (loggedIn)
        {
            ctx.Communities.Verify(c => c.GetCommunities(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Once);
            ctx.Communities.Verify(c => c.GetPublicCommunities(It.IsAny<CancellationToken>()), Times.Never);
        }
        else
        {
            ctx.Communities.Verify(c => c.GetPublicCommunities(It.IsAny<CancellationToken>()), Times.Once);
            ctx.Communities.Verify(c => c.GetCommunities(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }

    [Fact]
    [Trait("Verifies", "CMTY-006")]
    public async Task GetCommunityHidesPrivateCommunityFromNonMembers()
    {
        var ctx = new HandlerContext(currentUserId: Guid.NewGuid(), isLoggedIn: true);
        var privateCommunity = new Community(Name.From("Secret"), Guid.NewGuid(),
            CommunityPrivacyType.Private, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(privateCommunity);

        await Assert.ThrowsAsync<CommunityNotFoundException>(() =>
            ctx.Saga.Handle(new GetCommunityQuery(Name.From("Secret")), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CARD-001")]
    [Trait("Verifies", "FEEDS-009")]
    [Trait("Verifies", "FEEDS-010")]
    public async Task SessionCardsRenderOncePerChannelLanguage()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.Communities.Setup(c => c.GetCommunities(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityOverviewRecord(Name.From("Seoul"), CommunityPrivacyType.Public, 1, false, Guid.NewGuid()),
                new CommunityOverviewRecord(Name.From("Acme"), CommunityPrivacyType.Public, 1, false, Guid.NewGuid())
            });
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Seoul"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(Name.From("Seoul"), Guid.NewGuid(), CommunityPrivacyType.Public,
                new[] { userId }, new[] { new Community.ChannelConfiguration(111, "ko-KR") },
                new Dictionary<Guid, DateOnly?>(), false));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Acme"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
                new[] { userId }, new[] { new Community.ChannelConfiguration(222) },
                new Dictionary<Guid, DateOnly?>(), false));
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
            It.Is<IEnumerable<ulong>>(ids => ids.Count() == 1 && ids.First() == 111),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
            It.Is<IEnumerable<ulong>>(ids => ids.Count() == 1 && ids.First() == 222),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Localizer.Verify(l => l.Get("ko-KR", "passed 1 chart"), Times.Once);
        ctx.Localizer.Verify(l => l.Get(null, "passed 1 chart"), Times.Once);
    }

    [Theory]
    [InlineData(true, FeatureState.Live, new ulong[] { 1, 2, 3, 4 })]
    [InlineData(false, FeatureState.Live, new ulong[] { 1, 4 })]
    [InlineData(true, FeatureState.SemiDark, new ulong[] { 1, 4 })]
    [InlineData(false, FeatureState.SemiDark, new ulong[] { 1, 4 })]
    [Trait("Verifies", "FEEDS-010")]
    public async Task APrivatePlayersSessionGoesToNoBigRegionsAndNoStatesChannel(bool isPublic, FeatureState map,
        ulong[] channels)
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext(isLoggedIn: false, map: map);
        ctx.Users.Setup(u => u.GetUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(userId).WithIsPublic(isPublic).Build());
        var communities = new[] { Places.UnitedStates, "Oregon", "Latin America", "Example Crew" }
            .Select((name, at) => new Community(name, Guid.Empty, CommunityPrivacyType.Public, new[] { userId },
                new[] { new Community.ChannelConfiguration((ulong)at + 1) }, new Dictionary<Guid, DateOnly?>(), at < 3))
            .ToArray();
        ctx.Communities.Setup(c => c.GetCommunities(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(communities.Select(c => new CommunityOverviewRecord(c.Name, c.PrivacyType, 1, c.IsRegional, Guid.NewGuid())));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name name, CancellationToken _) => communities.Single(c => c.Name == name));
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, 950000);
        var sentTo = new List<ulong>();
        ctx.Bot.Setup(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(), It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>())).Callback((IEnumerable<RichBotMessage> _, IEnumerable<ulong> ids, CancellationToken _) => sentTo.AddRange(ids));

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            (chart.Id, true, HighlightFlags.None))));

        Assert.Equal(channels, sentTo);
    }

    [Fact]
    [Trait("Verifies", "CARD-001")]
    [Trait("Verifies", "FEEDS-009")]
    public async Task ACommunityDefaultLanguageBacksChannelsThatRegisteredWithoutOne()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.Communities.Setup(c => c.GetCommunities(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityOverviewRecord(Name.From("Tokyo"), CommunityPrivacyType.Public, 1, false, Guid.NewGuid())
            });
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Tokyo"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(Name.From("Tokyo"), Guid.NewGuid(), CommunityPrivacyType.Public,
                new[] { new CommunityMember(userId, CommunityRole.Member, CommunityPermission.None, null, null) },
                new[] { new Community.ChannelConfiguration(333) },
                new Dictionary<Guid, DateOnly?>(), false,
                Community.DefaultAdminPermissionsSeed, "ja-JP"));
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
            It.Is<IEnumerable<ulong>>(ids => ids.Count() == 1 && ids.First() == 333),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Localizer.Verify(l => l.Get("ja-JP", "passed 1 chart"), Times.Once);
        ctx.Localizer.Verify(l => l.Get(null, "passed 1 chart"), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-005")]
    public async Task AddingADiscordChannelStoresItsCultureAndConfirmsInThatLanguage()
    {
        var ctx = new HandlerContext();
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new AddDiscordChannelToCommunityCommand(Name.From("Acme"), null, 555, "ko-KR"),
            CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.Channels.Any(ch => ch.ChannelId == 555 && ch.Culture == "ko-KR")),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Localizer.Verify(l => l.Get("ko-KR", It.IsAny<string>(), It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-005")]
    public async Task AnUnsupportedChannelCultureIsStoredAsTheEnglishDefault()
    {
        var ctx = new HandlerContext();
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public, false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new AddDiscordChannelToCommunityCommand(Name.From("Acme"), null, 555, "xx-YY"),
            CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.Channels.Any(ch => ch.ChannelId == 555 && ch.Culture == null)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-007")]
    public async Task RemovingADiscordChannelSaysGoodbyeInItsRegisteredLanguage()
    {
        var ctx = new HandlerContext();
        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            Array.Empty<Guid>(), new[] { new Community.ChannelConfiguration(555, "ja-JP") },
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);

        await ctx.Saga.Handle(new RemoveDiscordChannelFromCommunityCommand(Name.From("Acme"), 555),
            CancellationToken.None);

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => !comm.Channels.Any()),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Localizer.Verify(l => l.Get("ja-JP", It.IsAny<string>(), It.IsAny<object[]>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-019")]
    public async Task NewTitlesWithNoSessionRenderAsARichTitlesCard()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);

        await ctx.Saga.Consume(BuildContext(new NewTitlesAcquiredEvent(userId,
            NewTitles: new[] { "First Title", "Second Title" },
            ParagonUpgrades: new Dictionary<string, string>(),
            Mix: MixEnum.Phoenix)));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Header!.Markdown.Contains("alice")
                && m.Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("🏅 **[First Title]** completed")
                    && t.Markdown.Contains("🏅 **[Second Title]** completed")))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TitlesCardRendersParagonGainsWithTheirGradeEmoji()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);

        await ctx.Saga.Consume(BuildContext(new NewTitlesAcquiredEvent(userId,
            NewTitles: Array.Empty<string>(),
            ParagonUpgrades: new Dictionary<string, string> { ["Expert Lv. 2"] = "PG" },
            Mix: MixEnum.Phoenix)));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("🏅 **[Expert Lv. 2]** paragon → #PLATE|PerfectGame#")))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-019")]
    public async Task Phoenix2TitlesCardCarriesTheMixPrefix()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);

        await ctx.Saga.Consume(BuildContext(new NewTitlesAcquiredEvent(userId,
            NewTitles: new[] { "First Title" },
            ParagonUpgrades: new Dictionary<string, string>(),
            Mix: MixEnum.Phoenix2)));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.All(m => m.Header!.Markdown.Contains("[Phoenix 2] "))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    [Trait("Verifies", "CARD-003")]
    [Trait("Verifies", "CARD-004")]
    public async Task Phoenix2ScoreCardIsPrefixedWithTheMixName()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20)
            .WithMix(MixEnum.Phoenix2).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Header!.Markdown.Contains("[Phoenix 2] ") && m.Header.Markdown.Contains("alice")
                && m.Footer!.Contains("#MIX|Phoenix2#"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-004")]
    public async Task PhoenixScoreCardStaysUnprefixedAndCarriesFlagsAndArt()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (chart.Id, true, HighlightFlags.PumbilityTop50))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                !m.Header!.Markdown.Contains("[Phoenix")
                && m.Blocks.OfType<RichBotSection>().Any(s => s.Thumbnail != null && s.Markdown.Contains("👑")))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-001")]
    [Trait("Verifies", "CARD-004")]
    public async Task ImportSizedEventsCollapseToOneDigestCard()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, Guid.NewGuid(),
            charts.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Count() == 1
                                                       && msgs.Single().Header!.Markdown.Contains("passed 30")),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-017")]
    public async Task DeepLinkButtonRendersOnlyForPublicPlayers()
    {
        var publicUser = Guid.NewGuid();
        var privateUser = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.Users.Setup(u => u.GetUser(publicUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(publicUser).WithName("open").WithIsPublic(true).Build());
        ctx.Users.Setup(u => u.GetUser(privateUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(privateUser).WithName("shy").WithIsPublic(false).Build());
        ctx.GivenUserCommunitiesWithChannel(publicUser, communityName: "Acme", channelId: 12345);
        ctx.GivenUserCommunitiesWithChannel(privateUser, communityName: "Bcme", channelId: 54321);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, publicUser, chart, score: 950000);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, privateUser, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(publicUser, MixEnum.Phoenix, sessionId,
            (chart.Id, true, HighlightFlags.None))));
        await ctx.Saga.Consume(BuildContext(CapturedEvent(privateUser, MixEnum.Phoenix, sessionId,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.All(m =>
                m.Links.Count == 1 && m.Links.Single().Url.ToString().Contains($"/Player/{publicUser}/Sessions")
                && m.Links.Single().Url.ToString().Contains(sessionId.ToString()))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.All(m => !m.Links.Any())),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(54321ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-009")]
    public async Task AHandfulOfUnflaggedScoresAllBecomeArtRows()
    {
        var userId = Guid.NewGuid();
        var charts = new[] { 18, 19, 20 }
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            charts.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotSection>().Count() == 3
                && msgs.Single().Blocks.OfType<RichBotSection>().All(s => s.Thumbnail != null)
                && !msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("-# More scores"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-009")]
    public async Task OneFlaggedScoreStillFillsTheArtRowsFromTheUnflaggedRest()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(10, 8)
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            charts.Select(c => (c.Id, true,
                c == charts[0] ? HighlightFlags.FolderDebut : HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotSection>().Count() == 5
                && msgs.Single().Blocks.OfType<RichBotSection>().All(s => s.Thumbnail != null)
                && msgs.Single().Blocks.OfType<RichBotSection>().First().Markdown.Contains("#DIFFICULTY|S10#")
                && msgs.Single().Blocks.OfType<RichBotSection>().Count(s => s.Markdown.Contains("-# ")) == 1),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-004")]
    [Trait("Verifies", "CARD-013")]
    [Trait("Verifies", "CARD-014")]
    public async Task PromotedArtRowsLeadThenMoreScoresBucketThenOverflow()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(10, 17)
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            charts.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Count() == 1
                && msgs.Single().Header!.Markdown.Contains("passed 17")
                && msgs.Single().Blocks.OfType<RichBotSection>().Count() == 5
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("-# More scores"))
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("+2 more"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-013")]
    public async Task MoreScoresStayDescendingByLevelWhenNotableOverflows()
    {
        var userId = Guid.NewGuid();
        var flaggedLow = Enumerable.Range(0, 11)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(5).Build()).ToArray();
        var plainHigh = new ChartBuilder().WithType(ChartType.Single).WithLevel(23).Build();
        var all = flaggedLow.Append(plainHigh).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, all, score: 950000);

        var changes = flaggedLow.Select(c => (c.Id, true, HighlightFlags.ScoreQuality90))
            .Append((plainHigh.Id, true, HighlightFlags.None)).ToArray();
        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null, changes)));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => MoreScoresAreLevelDescending(msgs)),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static bool MoreScoresAreLevelDescending(IEnumerable<RichBotMessage> msgs)
    {
        var rows = msgs.Single().Blocks.OfType<RichBotText>()
            .First(t => t.Markdown.StartsWith("-# More scores")).Markdown
            .Split('\n').Skip(1).ToArray();
        var levels = rows.Select(r =>
        {
            var start = r.IndexOf("#DIFFICULTY|", StringComparison.Ordinal) + "#DIFFICULTY|S".Length;
            var end = r.IndexOf('#', start);
            return int.Parse(r[start..end]);
        }).ToArray();
        return levels.SequenceEqual(levels.OrderByDescending(l => l));
    }

    [Fact]
    [Trait("Verifies", "CARD-011")]
    [Trait("Verifies", "CARD-013")]
    public async Task CompactBucketUpscoresCarryTheGainAndTheGradeTheyCrossed()
    {
        var userId = Guid.NewGuid();
        var singles = Enumerable.Range(10, 7)
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, singles.Append(coOp).ToArray(),
            score: 950000);
        var sent = new List<RichBotMessage>();
        ctx.Bot.Setup(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
                It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<RichBotMessage>, IEnumerable<ulong>, CancellationToken>(
                (msgs, _, _) => sent.AddRange(msgs))
            .Returns(Task.CompletedTask);

        var changes = singles.Select(c => Change(c, c == singles[1] ? 945000 : null))
            .Append(Change(coOp, 945000)).ToArray();
        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId,
            MixEnum.Phoenix, null, changes)));

        var card = Assert.Single(sent);
        Assert.Contains("**950,000** (+5,000) #LETTERGRADE|AAPlus|False# → #LETTERGRADE|AAA",
            BucketRow(card, "More scores", "S11"));
        var freshPass = BucketRow(card, "More scores", "S10");
        Assert.Contains("**950,000** #LETTERGRADE|AAA", freshPass);
        Assert.DoesNotContain("(+", freshPass);
        Assert.Contains("(+5,000) #LETTERGRADE|AAPlus|False# →", BucketRow(card, "Co-Op", "CoOp2"));
    }

    private static ScoreHighlightsCapturedEvent.HighlightedChange Change(Chart chart, int? oldScore)
    {
        return new ScoreHighlightsCapturedEvent.HighlightedChange(chart.Id, oldScore == null, oldScore,
            950000, "SuperbGame", false, HighlightFlags.None);
    }

    private static string BucketRow(RichBotMessage card, string label, string difficulty)
    {
        var blocks = card.Blocks.OfType<RichBotText>().ToArray();
        var row = blocks.Where(t => t.Markdown.StartsWith($"-# {label}"))
            .SelectMany(t => t.Markdown.Split('\n'))
            .FirstOrDefault(l => l.Contains($"#DIFFICULTY|{difficulty}#"));
        Assert.True(row != null, $"No {difficulty} row under \"{label}\". Card text blocks:\n"
                                 + string.Join("\n", blocks.Select(t => t.Markdown)));
        return row!;
    }

    [Fact]
    [Trait("Verifies", "CARD-005")]
    [Trait("Verifies", "CARD-006")]
    public async Task StatsAndAchievementsOpenTheCardAsTheirOwnSections()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);
        var milestones = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, sessionId, Now, 21480, 21530, null, null),
            new PlayerMilestoneRecord(MilestoneKind.SinglesCompetitiveGain, sessionId, Now, 21.416, 21.447,
                null, null),
            new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, sessionId, Now, null, null,
                "Intermediate Lv. 10", null)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, sessionId, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("📈 **PUMBILITY** 21,480 → **21,530** (+50)")
                    && t.Markdown.Contains("📈 **Singles competitive** 21.42 → **21.45**"))
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("🏅 **[Intermediate Lv. 10]** completed"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-005")]
    public async Task ALevelCrossingRidesThePumbilityLine()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 950000);
        var milestones = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, sessionId, Now, 17410.38, 17602.69, null, null)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, sessionId, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains(
                    "📈 **PUMBILITY** 17,410 → **17,603** (+192) · 🆙 **DIAMOND LV.3 → LV.4**"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-005")]
    public async Task TheGemTitleKeepsTheCardsLevelLineQuiet()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 950000);
        var milestones = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, sessionId, Now, 17950, 18010, null, null),
            new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, sessionId, Now, null, null,
                "[P.B] RED BERYL", null)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, sessionId, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("📈 **PUMBILITY** 17,950 → **18,010** (+60)"))
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("🏅 **[P.B] RED BERYL** completed"))
                && !msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("🆙"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-006")]
    public async Task FolderMovementRidesTheCardAsOneLineShowingOnlyWhatMoved()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);
        var milestones = new[]
        {
            Progress("S22", 80, PhoenixLetterGrade.AAPlus, 60, PhoenixLetterGrade.AAA),
            Progress("D23", 80, PhoenixLetterGrade.AAPlus, 60),
            Progress("D21", 60, PhoenixLetterGrade.S, null, PhoenixLetterGrade.AAAPlus),
            Progress("S24", 100, PhoenixLetterGrade.APlus, 80)
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("📈 #DIFFICULTY|S22# **60% → 80%** at AAA → AA+")
                && t.Markdown.Contains("📈 #DIFFICULTY|D23# **60% → 80%** at AA+")
                && t.Markdown.Contains("📈 #DIFFICULTY|D21# **60%** at AAA+ → S")
                && t.Markdown.Contains("🎉 #DIFFICULTY|S24# **80% → 100%** at A+ 🎉"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static PlayerMilestoneRecord Progress(string folder, int tier, PhoenixLetterGrade grade,
        int? fromTier = null, PhoenixLetterGrade? fromGrade = null) =>
        new(MilestoneKind.FolderProgress, null, Now, null, null, null,
            new FolderProgressDetail(folder, tier, grade, fromTier, fromGrade).Format());

    [Fact]
    [Trait("Verifies", "CARD-006")]
    public async Task EveryTitleCompletionIsListedWithNoNameCap()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);
        var milestones = Enumerable.Range(1, 12)
            .Select(i => new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, null, Now, null, null,
                $"Title {i}", null))
            .ToArray();

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null, milestones,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("**[Title 1]** completed")
                && t.Markdown.Contains("**[Title 11]** completed")
                && t.Markdown.Contains("**[Title 12]** completed")
                && !t.Markdown.Contains("more titles"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-006")]
    public async Task GenericProgressDeltasAlwaysRideTheTopSectionAlongsideCompletions()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
                new[]
                {
                    new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, null, Now, null, null,
                        "Advanced Lv. 1", null)
                },
                new[] { new TitleProgressDelta("Expert Lv. 4", 0.82, 0.86) },
                (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("🏅 **[Advanced Lv. 1]** completed")
                && t.Markdown.Contains("🏅 [Expert Lv. 4] 82% → **86%**"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-007")]
    public async Task WeeklyPlacementsFlexOnTheCardCappedAtFour()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(16, 6)
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);
        ctx.GivenWeeklyPlacements(charts.Select(c => new WeeklyPlacementRecord(c.Id, 2)).ToArray());

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            charts.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains($"🏆 **#2** on {charts[5].Song.Name} #DIFFICULTY|S21# weekly")
                && t.Markdown.Split('\n').Count(line => line.Contains("weekly")) == 4
                && !t.Markdown.Contains("#DIFFICULTY|S17# weekly"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-007")]
    public async Task WeeklyPlacementsBelowCompetitiveMinusFiveAreDropped()
    {
        var userId = Guid.NewGuid();
        var all = new[] { 21, 18, 16, 12 }
            .Select(l => new ChartBuilder().WithType(ChartType.Single).WithLevel(l).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, all, score: 950000);
        ctx.GivenCompetitive(singles: 22);
        ctx.GivenWeeklyPlacements(all.Select(c => new WeeklyPlacementRecord(c.Id, 3)).ToArray());

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            all.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("#DIFFICULTY|S21# weekly")
                && t.Markdown.Contains("#DIFFICULTY|S18# weekly")
                && !t.Markdown.Contains("#DIFFICULTY|S16# weekly")
                && !t.Markdown.Contains("#DIFFICULTY|S12# weekly"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-007")]
    public async Task AHalfDoubleFarBelowTheDoublesLevelOnRiseHasNoWeeklyLine()
    {
        var userId = Guid.NewGuid();
        var all = new[] { 21, 16 }
            .Select(l => new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(l).WithMix(MixEnum.Rise)
                .Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Rise, userId, all, score: 950000);
        ctx.GivenCompetitive(singles: 10, doubles: 22);
        ctx.GivenWeeklyPlacements(all.Select(c => new WeeklyPlacementRecord(c.Id, 3)).ToArray());

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Rise, null,
            all.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                t.Markdown.Contains("#DIFFICULTY|HD21# weekly")
                && !t.Markdown.Contains("#DIFFICULTY|HD16# weekly"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-004")]
    [Trait("Verifies", "CARD-009")]
    [Trait("Verifies", "CARD-013")]
    [Trait("Verifies", "CARD-014")]
    public async Task CoOpsShowAsACompactBucketCappedAtFive()
    {
        var userId = Guid.NewGuid();
        var coOps = Enumerable.Range(0, 12)
            .Select(_ => new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, coOps, score: 993000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            coOps.Select(c => (c.Id, false, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotSection>().Count() == 5
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("-# Co-Op")
                    && t.Markdown.Split('\n').Count(l => l.Contains("#DIFFICULTY|")) == 5)
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("+2 more: CO-OP ×2"))
                && msgs.Single().Header!.Markdown.Contains("CO-OP")),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-010")]
    [Trait("Verifies", "CARD-012")]
    public async Task OnlyTheSessionsBiggestGainCarriesTheBigGainCaption()
    {
        var userId = Guid.NewGuid();
        var biggest = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var smaller = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, new[] { biggest, smaller }, score: 950000);

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId, MixEnum.Phoenix,
            null,
            new[]
            {
                new ScoreHighlightsCapturedEvent.HighlightedChange(biggest.Id, false, 922296, 950000,
                    "TalentedGame", false, HighlightFlags.None),
                new ScoreHighlightsCapturedEvent.HighlightedChange(smaller.Id, false, 938000, 950000,
                    "TalentedGame", false, HighlightFlags.None)
            })));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotSection>().Count() == 2
                && msgs.Single().Blocks.OfType<RichBotSection>()
                    .Count(s => s.Markdown.Contains("💥 Biggest gain of the session")) == 1
                && msgs.Single().Blocks.OfType<RichBotSection>()
                    .Single(s => s.Markdown.Contains("💥 Biggest gain of the session")).Markdown
                    .Contains("#DIFFICULTY|S21#")),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-010")]
    [Trait("Verifies", "GHOST-006")]
    public async Task AGhostChartsUpscoreIsNeverTheSessionsBiggestGain()
    {
        var userId = Guid.NewGuid();
        var ghost = new ChartBuilder().WithMix(MixEnum.Rise).WithType(ChartType.Single).WithLevel(23).AsGhost()
            .Build();
        var ordinary = new ChartBuilder().WithMix(MixEnum.Rise).WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Rise, userId, new[] { ghost, ordinary }, score: 950000);

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId, MixEnum.Rise, null,
            new[]
            {
                new ScoreHighlightsCapturedEvent.HighlightedChange(ghost.Id, false, 912000, 950000, null, false,
                    HighlightFlags.None),
                new ScoreHighlightsCapturedEvent.HighlightedChange(ordinary.Id, false, 938000, 950000, null, false,
                    HighlightFlags.None)
            })));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotSection>()
                    .Single(s => s.Markdown.Contains("💥 Biggest gain of the session")).Markdown
                    .Contains("#DIFFICULTY|S21#")),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-012")]
    public async Task EnrichedCaptionsRenderRankPeersAndOrdinal()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(24).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 972000);
        var detail = new HighlightDetail(PumbilityRank: 4, FolderDebutOrdinal: 1, PeerCount: 47,
            PeerBetterCount: 2, PeerPgCount: 0, SkillTitleName: "[DRILL] Lv.10", SkillTitleScore: 972000,
            SkillTitleThreshold: 990000);
        var change = new ScoreHighlightsCapturedEvent.HighlightedChange(chart.Id, true, null, 972000,
            "SuperbGame", false,
            HighlightFlags.PumbilityTop50 | HighlightFlags.ScoreQuality90 | HighlightFlags.TitleProgress
            | HighlightFlags.FolderDebut, detail);

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId, MixEnum.Phoenix,
            null, new[] { change })));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotSection>().Any(s =>
                s.Markdown.Contains("👑 #4 in your PUMBILITY")
                && s.Markdown.Contains("📊 #3 of 47 peers")
                && s.Markdown.Contains("🆕 First D24")
                && !s.Markdown.Contains("[DRILL]")
                && !s.Markdown.Contains("Title progress"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-003")]
    public async Task TheAccentStripeIsTheMixBrandColor()
    {
        var userId = Guid.NewGuid();
        var phoenixChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var phoenix2Chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20)
            .WithMix(MixEnum.Phoenix2).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, phoenixChart, score: 950000);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, phoenix2Chart, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (phoenixChart.Id, true, HighlightFlags.None))));
        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            (phoenix2Chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().AccentColor == MixEnum.Phoenix.GetAccentColor()),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().AccentColor == MixEnum.Phoenix2.GetAccentColor()),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-006")]
    public async Task MilestoneBannerLeadsTheCardAsItsOwnBand()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);
        var lamps = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.FolderPassLamp, null, Now, null, null, null, "D20"),
            new PlayerMilestoneRecord(MilestoneKind.FolderPlateLamp, null, Now, null, null, null,
                "D20|FairGame")
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null, lamps,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("#DIFFICULTY|D20# **All passed!**")
                    && t.Markdown.Contains("**All #PLATE|FairGame# or better**")))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-002")]
    public async Task AQuietSnapshotPostsNoCard()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Rise, userId, chart, score: 975000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Rise, null,
            (chart.Id, true, HighlightFlags.None)) with { Announce = false }));

        ctx.Bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CARD-003")]
    [Trait("Verifies", "CARD-006")]
    [Trait("Verifies", "CARD-011")]
    public async Task ARiseCardWritesItsGradeMarkAndLampInRisesOwnArt()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Rise, userId, chart, score: 975000);
        var lamps = new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.FolderPlateLamp, null, Now, null, null, null,
                "HD20|UltimateGame")
        };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Rise, null, lamps,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Header!.Markdown.Contains("[Rise] ")
                && m.Footer!.Contains("#MIX|Rise#")
                && AllMarkdown(m).Contains("#LETTERGRADE|Rise/SS|False##PLATE|Rise/SuperbGame#")
                && AllMarkdown(m).Contains("**All #PLATE|Rise/UltimateGame# or better**"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-009")]
    [Trait("Verifies", "CARD-011")]
    [Trait("Verifies", "CARD-012")]
    public async Task FlaggedRowsLeadTheCardAndSpellOutTheirFlags()
    {
        var userId = Guid.NewGuid();
        var flaggedChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var plainChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, new[] { flaggedChart, plainChart },
            score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (flaggedChart.Id, true, HighlightFlags.ScoreQuality90 | HighlightFlags.FolderDebut),
            (plainChart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Any(m =>
                m.Blocks.OfType<RichBotSection>().First(s => s.Thumbnail != null).Markdown
                    .Contains($"**[{flaggedChart.Song.Name}]")
                && m.Blocks.OfType<RichBotSection>().First(s => s.Thumbnail != null).Markdown
                    .Contains("-# 📊 Top scores among peers · 🆕 Folder debut")
                && m.Blocks.OfType<RichBotDivider>().Count() > 1)),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-006")]
    public async Task DigestCardCarriesTheMilestoneBannerToo()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);
        var lamps = new[]
            { new PlayerMilestoneRecord(MilestoneKind.FolderPassLamp, null, Now, null, null, null, "S18") };

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, Guid.NewGuid(), lamps,
            charts.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Count() == 1
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("#DIFFICULTY|S18# **All passed!**"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-014")]
    [Trait("Verifies", "CARD-016")]
    public async Task TheFolderBreakdownSurvivesAScoreHeavyCard()
    {
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(0, 40)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            charts.Select(c => (c.Id, true, HighlightFlags.ScoreQuality90)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("#DIFFICULTY|S20# 1/40"))
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains(" more:"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-016")]
    [Trait("Verifies", "HMLIST-010")]
    public async Task AFoldersBubbleOnTheCardStandsForNoChartSoItCannotGlow()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName("Conflict").WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, new[] { chart }, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null, (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("#DIFFICULTY|S21# 1/1"))
                && msgs.Single().Blocks.OfType<RichBotSection>().Any(s => s.Markdown.StartsWith($"#DIFFICULTY|S21|{chart.Id:N}# [Conflict]"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-016")]
    [Trait("Verifies", "GHOST-003")]
    public async Task AGhostChartsPassIsOnTheCardAndInNoFolder()
    {
        var userId = Guid.NewGuid();
        var ordinary = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName("Conflict").WithType(ChartType.Single)
            .WithLevel(17).Build();
        var ghost = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName("Midnight Sonata")
            .WithType(ChartType.Single).WithLevel(23).AsGhost().Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Rise, userId, new[] { ordinary, ghost }, score: 950000);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Rise, null,
            (ordinary.Id, true, HighlightFlags.None), (ghost.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs =>
                msgs.Single().Blocks.OfType<RichBotSection>().Any(s => s.Markdown.Contains("Midnight Sonata"))
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("#DIFFICULTY|S17# 1/2"))
                && msgs.Single().Blocks.OfType<RichBotText>().All(t => !t.Markdown.Contains("#DIFFICULTY|S23# 1/"))),
            It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, "HD26", "HD25", "HD18", "#DIFFICULTY|D21#")]
    [InlineData(MixEnum.Rise, ChartType.Single, "#DIFFICULTY|HD26#", "#DIFFICULTY|HD25#", "#DIFFICULTY|HD18#",
        "#DIFFICULTY|S21#")]
    [Trait("Verifies", "BOT-018")]
    [Trait("Verifies", "CARD-011")]
    public async Task AHalfDoubleIsWrittenOutWhereTheMixHasDoublesTooAndWearsTheirBubbleWhereItHasNone(MixEnum mix,
        ChartType besideType, string passed, string upscored, string compact, string beside)
    {
        var userId = Guid.NewGuid();
        Chart On(ChartType type, int level) => new ChartBuilder().WithMix(mix).WithSongName("Conflict")
            .WithType(type).WithLevel(level).Build();
        var pass = On(ChartType.HalfDouble, 26);
        var upscore = On(ChartType.HalfDouble, 25);
        var more = On(ChartType.HalfDouble, 18);
        var fillers = new[] { On(ChartType.Single, 24), On(ChartType.Single, 23), On(besideType, 21) };
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(mix, userId, fillers.Concat(new[] { pass, upscore, more }).ToArray(),
            score: 950000);
        var sent = new List<RichBotMessage>();
        ctx.Bot.Setup(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
                It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<RichBotMessage>, IEnumerable<ulong>, CancellationToken>(
                (msgs, _, _) => sent.AddRange(msgs))
            .Returns(Task.CompletedTask);

        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId, mix, null,
            fillers.Append(pass).Append(more).Select(c => Change(c, null)).Append(Change(upscore, 945000))
                .ToArray())));

        var card = Assert.Single(sent);
        var rows = card.Blocks.OfType<RichBotSection>().Select(s => EmojiTokens.WithoutTheCharts(s.Markdown)).ToArray();
        Assert.Equal(5, rows.Length);
        Assert.StartsWith($"{passed} [Conflict]", rows[0]);
        Assert.StartsWith($"{upscored} [Conflict]", rows[1]);
        Assert.StartsWith($"{beside} [Conflict]", rows[4]);
        Assert.Contains($"\n{compact} Conflict — ",
            card.Blocks.OfType<RichBotText>().Single(t => t.Markdown.StartsWith("-# More scores")).Markdown);
    }

    [Fact]
    [Trait("Verifies", "CARD-015")]
    public async Task ACrossMixReclearGetsAnAsteriskAndAFootnote()
    {
        var userId = Guid.NewGuid();
        var reclaimed = new ChartBuilder().WithSongName("Reclaimed").WithType(ChartType.Single).WithLevel(18)
            .WithMix(MixEnum.Phoenix2).Build();
        var fresh = new ChartBuilder().WithSongName("Fresh").WithType(ChartType.Single).WithLevel(17)
            .WithMix(MixEnum.Phoenix2).Build();
        var higher = Enumerable.Range(19, 5)
            .Select(l => new ChartBuilder().WithSongName($"Higher{l}").WithType(ChartType.Single).WithLevel(l)
                .WithMix(MixEnum.Phoenix2).Build()).ToArray();
        var all = new[] { reclaimed, fresh }.Concat(higher).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, all, score: 960000);
        ctx.GivenCrossMixPasses(MixEnum.Phoenix, userId, reclaimed);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            all.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotText>().Any(t =>
                    t.Markdown.Contains("Reclaimed\\*")
                    && t.Markdown.Contains("Fresh")
                    && !t.Markdown.Contains("Fresh\\*"))
                && msgs.Single().Footer!.Contains("\\* = reclears")),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-015")]
    public async Task ABrokenClearInAnotherMixDoesNotCountAsAReclear()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithSongName("Bricked").WithType(ChartType.Single).WithLevel(18)
            .WithMix(MixEnum.Phoenix2).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, chart, score: 960000);
        ctx.Scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(chart.Id, 700000, PhoenixPlate.SuperbGame, true, Now) });

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            (chart.Id, true, HighlightFlags.None))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => !msgs.Single().Footer!.Contains("reclears")
                && msgs.Single().Blocks.OfType<RichBotText>().All(t => !t.Markdown.Contains("Bricked\\*"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-015")]
    public async Task AReclearFromLegacyXxIsMarkedToo()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithSongName("Throwback").WithType(ChartType.Single).WithLevel(18)
            .WithMix(MixEnum.Phoenix2).Build();
        var higher = Enumerable.Range(19, 5)
            .Select(l => new ChartBuilder().WithSongName($"Higher{l}").WithType(ChartType.Single).WithLevel(l)
                .WithMix(MixEnum.Phoenix2).Build()).ToArray();
        var all = new[] { chart }.Concat(higher).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix2, userId, all, score: 960000);
        ctx.Scores.Setup(s => s.GetBestXXAttempts(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BestXXChartAttempt(chart, new XXChartAttempt(XXLetterGrade.A, false, null, Now))
            });

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix2, null,
            all.Select(c => (c.Id, true, HighlightFlags.None)).ToArray())));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Footer!.Contains("\\* = reclears")
                && msgs.Single().Blocks.OfType<RichBotText>().Any(t => t.Markdown.Contains("Throwback\\*"))),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CARD-011")]
    [Trait("Verifies", "CARD-015")]
    public async Task AFlaggedReclearKeepsItsBoldLinkThenTrailsTheAsterisk()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithSongName("Encore").WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 985000);
        ctx.GivenCrossMixPasses(MixEnum.Phoenix2, userId, chart);

        await ctx.Saga.Consume(BuildContext(CapturedEvent(userId, MixEnum.Phoenix, null,
            (chart.Id, true, HighlightFlags.PumbilityTop50))));

        ctx.Bot.Verify(b => b.SendRichMessages(
            It.Is<IEnumerable<RichBotMessage>>(msgs => msgs.Single().Blocks.OfType<RichBotSection>().Any(s =>
                    s.Thumbnail != null && s.Markdown.Contains($"**[{chart.Song.Name}]") && s.Markdown.Contains(")**\\*"))
                && msgs.Single().Footer!.Contains("\\* = reclears")),
            It.Is<IEnumerable<ulong>>(ids => ids.Contains(12345ul)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ScoreHighlightsCapturedEvent CapturedEvent(Guid userId, MixEnum mix, Guid? sessionId,
        params (Guid ChartId, bool IsNewPass, HighlightFlags Flags)[] changes)
    {
        return CapturedEvent(userId, mix, sessionId, Array.Empty<PlayerMilestoneRecord>(), changes);
    }

    private static ScoreHighlightsCapturedEvent CapturedEvent(Guid userId, MixEnum mix, Guid? sessionId,
        PlayerMilestoneRecord[] milestones,
        params (Guid ChartId, bool IsNewPass, HighlightFlags Flags)[] changes)
    {
        return CapturedEvent(userId, mix, sessionId, milestones, Array.Empty<TitleProgressDelta>(), changes);
    }

    private static ScoreHighlightsCapturedEvent CapturedEvent(Guid userId, MixEnum mix, Guid? sessionId,
        PlayerMilestoneRecord[] milestones, TitleProgressDelta[] titleProgress,
        params (Guid ChartId, bool IsNewPass, HighlightFlags Flags)[] changes)
    {
        return ScoreHighlightsCapturedEvent.Create(Now, userId, mix, sessionId,
            changes.Select(c => new ScoreHighlightsCapturedEvent.HighlightedChange(c.ChartId, c.IsNewPass,
                c.IsNewPass ? null : 900000, 950000, "SuperbGame", false, c.Flags)).ToArray(), milestones,
            titleProgress);
    }

    [Fact]
    public async Task PhoenixRecordsForACommunityThatDoesNotExistIsAnEmptyBoard()
    {
        var ctx = new HandlerContext();
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Community?)null);

        var result = await ctx.Saga.Handle(
            new GetPhoenixRecordsForCommunityQuery("World", Guid.NewGuid(), MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Empty(result);
        ctx.Scores.Verify(s => s.GetPhoenixScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "CHARTLB-002")]
    [Trait("Verifies", "CMTY-006")]
    [InlineData(CommunityPrivacyType.Private, "a member", new[] { 994_000, 981_000 })]
    [InlineData(CommunityPrivacyType.Private, "a banned player", new int[0])]
    [InlineData(CommunityPrivacyType.Private, "another player", new int[0])]
    [InlineData(CommunityPrivacyType.Private, "a visitor", new int[0])]
    [InlineData(CommunityPrivacyType.Public, "a member", new[] { 994_000, 981_000 })]
    [InlineData(CommunityPrivacyType.Public, "a banned player", new[] { 994_000 })]
    [InlineData(CommunityPrivacyType.PublicWithCode, "another player", new[] { 994_000 })]
    [InlineData(CommunityPrivacyType.Public, "a visitor", new[] { 994_000 })]
    public async Task ACommunitysMembersSeeItsWholeBoardAndAnybodyElseItsPublicPlayersOrNothingOfAPrivateOne(
        CommunityPrivacyType privacy, string who, int[] seen)
    {
        var (viewer, open, hidden, chartId) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var ctx = new HandlerContext(viewer, who != "a visitor");
        CommunityMember In(Guid player, CommunityRole role) => new(player, role, CommunityPermission.None, null, null);
        var members = new List<CommunityMember> { In(open, CommunityRole.Member), In(hidden, CommunityRole.Member) };
        if (who == "a member") members.Add(In(viewer, CommunityRole.Member));
        if (who == "a banned player") members.Add(In(viewer, CommunityRole.Banned));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Murlocs"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(Name.From("Murlocs"), Guid.Empty, privacy, members,
                Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false,
                CommunityPermission.None, null));
        ctx.Scores.Setup(s => s.GetPhoenixScores(MixEnum.Phoenix, It.Is<IEnumerable<Guid>>(ids => ids.Contains(open) && ids.Contains(hidden)),
                chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserPhoenixScore(open, chartId, Name.From("MURLOC"), 994_000, null, false),
                new UserPhoenixScore(hidden, chartId, Name.From("Anonymous"), 981_000, null, false, false)
            });

        var result = await ctx.Saga.Handle(
            new GetPhoenixRecordsForCommunityQuery("Murlocs", chartId, MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Equal(seen, result.Select(score => (int)score.Score));
    }

    [Fact]
    public async Task CommunityCountReturnsTheNonRegionalCount()
    {
        var ctx = new HandlerContext();
        ctx.Communities.Setup(c => c.CountNonRegionalCommunities(It.IsAny<CancellationToken>()))
            .ReturnsAsync(58);

        var result = await ctx.Saga.Handle(new GetCommunityCountQuery(), CancellationToken.None);

        Assert.Equal(58, result);
    }

    private static Community CommunityOf(CommunityPrivacyType privacy, params Guid[] members)
    {
        return new Community(Name.From("Acme"), Guid.NewGuid(), privacy, members,
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false);
    }

    [Theory]
    [InlineData(CommunityPrivacyType.Public)]
    [InlineData(CommunityPrivacyType.PublicWithCode)]
    [Trait("Verifies", "CMTY-006")]
    public async Task MembersForViewerAnswerAnyoneOnAListedCommunity(CommunityPrivacyType privacy)
    {
        var ctx = new HandlerContext();
        var member = Guid.NewGuid();
        ctx.Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommunityOf(privacy, member));

        var asStranger = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Acme"), Guid.NewGuid()), CancellationToken.None);
        var asNobody = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Acme"), null), CancellationToken.None);

        Assert.Equal(new[] { member }, asStranger!.ToArray());
        Assert.Equal(new[] { member }, asNobody!.ToArray());
    }

    [Fact]
    [Trait("Verifies", "CMTY-006")]
    public async Task MembersForViewerOnAPrivateCommunityAnswerOnlyAMemberAndHideLikeAnUnknownName()
    {
        var ctx = new HandlerContext();
        var member = Guid.NewGuid();
        var other = Guid.NewGuid();
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Acme"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CommunityOf(CommunityPrivacyType.Private, member, other));
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Nowhere"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Community?)null);

        var asMember = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Acme"), member), CancellationToken.None);
        var asStranger = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Acme"), Guid.NewGuid()), CancellationToken.None);
        var asNobody = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Acme"), null), CancellationToken.None);
        var unknown = await ctx.Saga.Handle(
            new GetCommunityMembersForViewerQuery(Name.From("Nowhere"), member), CancellationToken.None);

        Assert.Equal(new HashSet<Guid> { member, other }, asMember);
        Assert.Null(asStranger);
        Assert.Null(asNobody);
        Assert.Null(unknown);
    }

    private sealed class HandlerContext
    {
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public Mock<ICommunityRepository> Communities { get; } = new();
        public Mock<IBotClient> Bot { get; } = new();
        public Mock<IUserReader> Users { get; } = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public Mock<IPlayerStatsReader> PlayerStats { get; } = new();
        public Mock<IMediator> Mediator { get; } = new();
        public Mock<IDateTimeOffsetAccessor> DateTime { get; } = FakeDateTime.At(Now);
        public Mock<ILocalizedTextAccessor> Localizer { get; } = new();
        public Mock<IBus> Bus { get; } = new();
        public CommunitySaga Saga { get; }

        public HandlerContext(Guid? currentUserId = null, bool isLoggedIn = true,
            FeatureState map = FeatureState.SemiDark)
        {
            var id = currentUserId ?? Guid.NewGuid();
            CurrentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(id).Build());
            CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(isLoggedIn);
            Localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>()))
                .Returns((string? _, string key) => key);
            Localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string? _, string key, object[] args) => string.Format(key, args));
            Communities.Setup(c => c.GetCommunities(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
            Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Scores.Setup(s => s.GetBestScoresWithGhosts(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Scores.Setup(s => s.GetBestXXAttempts(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
            PlayerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Stats(0, 0));
            Saga = new CommunitySaga(CurrentUser.Object, Communities.Object, Bot.Object, Users.Object,
                Charts.Object, Scores.Object, Mediator.Object, PlayerStats.Object, DateTime.Object,
                Localizer.Object, Bus.Object, ACommunityMap.FinderOver(Communities, CurrentUser, map));
        }

        private static PlayerStatsRecord Stats(double singlesCompetitive, double doublesCompetitive)
        {
            return new PlayerStatsRecord(Guid.Empty, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1,
                0, singlesCompetitive, doublesCompetitive);
        }

        public void GivenCompetitive(double singles, double doubles = 0)
        {
            PlayerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Stats(singles, doubles));
        }

        public void GivenCommunityExists(string name)
        {
            Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == name),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Community(Name.From(name), Guid.Empty, CommunityPrivacyType.Public, true));
        }

        public void GivenHardmodeOn(Guid userId)
        {
            Mediator.Setup(m => m.Send(It.Is<GetUserUiSettingsQuery>(q => q.UserId == userId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    [HardmodeOptIn.SettingKey] = "true"
                });
        }

        public void GivenUser(Guid userId, string name)
        {
            Users.Setup(u => u.GetUser(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserBuilder().WithId(userId).WithName(name).Build());
        }

        public void GivenScoreAnnouncementLookups(MixEnum mix, Guid userId, Chart chart, int score)
        {
            Scores.Setup(s => s.GetBestScoresWithGhosts(mix, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.SuperbGame, false, Now)
                });
            Scores.Setup(s => s.GetClearCount(mix, userId, chart.Type, chart.Level,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
            Charts.Setup(c => c.GetCharts(mix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                    It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { chart });
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { chart });
            Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, double>());
            GivenSnapshotSideReads();
        }

        public void GivenScoreAnnouncementLookups(MixEnum mix, Guid userId, Chart[] charts, int score)
        {
            Scores.Setup(s => s.GetBestScoresWithGhosts(mix, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts.Select(c =>
                    new RecordedPhoenixScore(c.Id, score, PhoenixPlate.SuperbGame, false, Now)).ToArray());
            Scores.Setup(s => s.GetClearCount(mix, userId, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
            Charts.Setup(c => c.GetCharts(mix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                    It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
            Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, double>());
            GivenSnapshotSideReads();
        }

        private void GivenSnapshotSideReads()
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetUserWeeklyPlacementsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<WeeklyPlacementRecord>());
            Mediator.Setup(m => m.Send(It.IsAny<GetCoOpRatingsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<CoOpRating>());
        }

        public void GivenWeeklyPlacements(params WeeklyPlacementRecord[] placements)
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetUserWeeklyPlacementsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(placements);
        }

        public void GivenCrossMixPasses(MixEnum mix, Guid userId, params Chart[] charts)
        {
            Scores.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts.Select(c =>
                    new RecordedPhoenixScore(c.Id, 950000, PhoenixPlate.SuperbGame, false, Now)).ToArray());
        }

        public void GivenUserCommunitiesWithChannel(Guid userId, string communityName, ulong channelId)
        {
            Communities.Setup(c => c.GetCommunities(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new CommunityOverviewRecord(Name.From(communityName), CommunityPrivacyType.Public,
                        MemberCount: 1, IsRegional: false, CommunityId: Guid.NewGuid())
                });
            Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == communityName),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Community(Name.From(communityName), Guid.NewGuid(),
                    CommunityPrivacyType.Public,
                    new[] { userId },
                    new[]
                    {
                        new Community.ChannelConfiguration(channelId)
                    },
                    new Dictionary<Guid, DateOnly?>(), false));
        }
    }

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }
}
