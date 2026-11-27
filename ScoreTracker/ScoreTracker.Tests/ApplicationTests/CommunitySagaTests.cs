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
        // All three pools, because PUMBILITY does all three (D20). The skull replaces the chart
        // emoji rather than joining it: in a plain-text feed with no colour, the glyph is the
        // only thing keeping the two families apart.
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
        // Both facts about one score, on one caption line - the crown's own rule applied to the
        // skull rather than a second row for the second fact.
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
        // Every account starts off (D30). The crown and the PUMBILITY line stay; every skull goes,
        // including the one on a score's caption and the three pool lines.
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
        // Any flag promotes a score to an art row, so the strip has to happen before the rows are
        // picked: five S22s outrank an S14 whose only flag was the skull.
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
        // DrMurloc's real 2026-09-15 session (D33): combined crossed BRONZE, singles five
        // INTERMEDIATE rungs, doubles none. No level-up on the Hardmode line, because the
        // batch crossed into a gem and the BRONZE line already says it.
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

    /// <summary>DrMurloc's real 2026-09-15 milestones: PUMBILITY plus all three Hardmode pools.</summary>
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
        // Writing the aggregate back would persist the member set as it looked when the handler
        // loaded it, dropping anyone who joined while this join was in flight.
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

        // An outside viewer sees no private-profile rows; the member themselves sees the row.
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
        // Two communities, two channel languages: the card data is gathered once, the card
        // renders per culture, and each channel gets its own language's send.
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

    [Fact]
    [Trait("Verifies", "CARD-001")]
    [Trait("Verifies", "FEEDS-009")]
    public async Task ACommunityDefaultLanguageBacksChannelsThatRegisteredWithoutOne()
    {
        // The channel registered with no language, but the creator set a community default:
        // the card renders in the community's language instead of English.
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
        // The public confirmation renders in the channel's just-registered language.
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
        // Zero-score imports (and admin recomputes) still surface title completions — now as
        // a rich card in the session card's language, not a plain-text list (owner Q1=a).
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
        // Locked decision (plan doc): Discord posts get a "[Phoenix 2]" prefix while
        // both mixes run in parallel. Lookups must follow the event's mix so the
        // card reads the Phoenix 2 ledger slice.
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
        // Phoenix is today's default context — its cards must NOT gain a prefix. The
        // capture flags render as glyphs on the pass rows.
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
        // Above the digest threshold, one calm card per event — never a message wall.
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
        // Owner call: with nothing flagged, every score becomes a jacket art row (up to the cap) —
        // three passes make three art rows that ARE the whole highlights section, nothing spilling
        // to a compact bucket. The card is never a bare text list.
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
        // The highlights section fills to the art cap regardless of how many scores earned a flag:
        // a batch with a single flagged chart shows five jackets, not one jacket over a bare list.
        // The flagged chart leads and is the only one carrying a caption.
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(10, 8) // S10..S17
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, charts, score: 950000);

        // The flag lands on the LOWEST chart, so only the notable-first ordering can float it up.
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
        // The promoted top 5 lead with art; the next 10 fill the compact "More scores" bucket, the
        // rest compress into "+N more", and the folder progress + header totals still summarize.
        var userId = Guid.NewGuid();
        var charts = Enumerable.Range(10, 17) // S10..S26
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
        // Bug: when the notable bucket overflows its cap, the extra flagged (low-level) rows
        // used to leak into "More scores" ahead of higher-level unflagged charts — two
        // descending runs, not one. The bucket must be a single level-desc run.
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

    // The "More scores" bucket, minus its label line, must be sorted by level descending.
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
        // An upscore that falls to a compact bucket reads like one that won an art row — the
        // gain, then the grade it came from. Both buckets ("More scores" and "Co-op") do it; a
        // fresh pass has nothing to compare against and stays bare. Gains sit under the 💥
        // threshold so nothing gets promoted out of the buckets.
        var userId = Guid.NewGuid();
        var singles = Enumerable.Range(10, 7) // S10..S16 — the top five take the art rows
            .Select(level => new ChartBuilder().WithType(ChartType.Single).WithLevel(level).Build())
            .ToArray();
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, singles.Append(coOp).ToArray(),
            score: 950000);
        // The card is captured and asserted on afterwards rather than matched inside an It.Is
        // predicate: the row assertions then name which expectation broke and print the card,
        // instead of collapsing into one opaque "0 matching invocations".
        var sent = new List<RichBotMessage>();
        ctx.Bot.Setup(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(),
                It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<RichBotMessage>, IEnumerable<ulong>, CancellationToken>(
                (msgs, _, _) => sent.AddRange(msgs))
            .Returns(Task.CompletedTask);

        // S11 and the co-op upscore off 945,000 (AA+ → AAA); every other chart is a fresh pass.
        var changes = singles.Select(c => Change(c, c == singles[1] ? 945000 : null))
            .Append(Change(coOp, 945000)).ToArray();
        await ctx.Saga.Consume(BuildContext(ScoreHighlightsCapturedEvent.Create(Now, userId,
            MixEnum.Phoenix, null, changes)));

        var card = Assert.Single(sent);
        Assert.Contains("**950,000** (+5,000) #LETTERGRADE|AAPlus|False# → #LETTERGRADE|AAA",
            BucketRow(card, "More scores", "S11"));
        var freshPass = BucketRow(card, "More scores", "S10");
        // The score runs straight into the grade — no gain fragment between them.
        Assert.Contains("**950,000** #LETTERGRADE|AAA", freshPass);
        Assert.DoesNotContain("(+", freshPass);
        Assert.Contains("(+5,000) #LETTERGRADE|AAPlus|False# →", BucketRow(card, "Co-Op", "CoOp2"));
    }

    private static ScoreHighlightsCapturedEvent.HighlightedChange Change(Chart chart, int? oldScore)
    {
        return new ScoreHighlightsCapturedEvent.HighlightedChange(chart.Id, oldScore == null, oldScore,
            950000, "SuperbGame", false, HighlightFlags.None);
    }

    // One row out of a labelled compact bucket, picked by its difficulty token. A missing bucket
    // or row fails here, naming what it looked for and printing the card, so a moved bucket label
    // or row format says which one moved. It must not hand a substitute string back to the caller:
    // a dump of the card satisfies the callers' Assert.Contains and passes a broken test.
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
        // The crossing is the PUMBILITY line's headline, not a second stats row — the block is
        // budget-reserved and the label is the game's own notation (docs/design/pumbility-levels.md §5).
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
        // Crossing into RED BERYL LV.1 IS the [P.B] RED BERYL title, and the achievements block
        // already announces it — the PUMBILITY line stays plain rather than saying it twice.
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
        // Discord gets the full spectrum, unlike the homepage widget: a shallow tier and a
        // sub-S grade both belong here (docs/design/folder-level-progression.md §5.5).
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenUser(userId, name: "alice");
        ctx.GivenUserCommunitiesWithChannel(userId, communityName: "Acme", channelId: 12345);
        ctx.GivenScoreAnnouncementLookups(MixEnum.Phoenix, userId, chart, score: 950000);
        var milestones = new[]
        {
            // Both halves moved.
            Progress("S22", 80, PhoenixLetterGrade.AAPlus, 60, PhoenixLetterGrade.AAA),
            // Tier only — no grade clause.
            Progress("D23", 80, PhoenixLetterGrade.AAPlus, 60),
            // Grade only — no arrow on the percent.
            Progress("D21", 60, PhoenixLetterGrade.S, null, PhoenixLetterGrade.AAAPlus),
            // A lamp takes the confetti.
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
        // Owner call: titles are the card's top priority — list them ALL (the 4000-char
        // budget is the only backstop), never "…and N more titles".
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
        // Owner call (D3): generic title progress shows up top ALWAYS, not only as a
        // nothing-completed fallback — a completion and a delta coexist, both bracketed.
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
        // Owner call: weekly inclusion follows the same competitive − 5 gate as the peer
        // flag. For a 22-competitive player, weekly placements on S16/S12 are noise; the
        // S21/S18 placements stay.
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

        // A co-op-only session still fills the art rows — the highlights section takes the top 5
        // rather than rendering nothing. The rest fall to the compact co-op bucket (capped at 5),
        // the remainder compressing with a CO-OP count; header marks CO-OP.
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

        // biggest: +27,704; smaller: +12,000 — over the threshold too, but only the session's
        // single biggest gain carries the 💥 caption. Both still take art rows: the highlights
        // section fills to the art cap regardless of how many scores earned a caption.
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
    [Trait("Verifies", "CARD-012")]
    public async Task EnrichedCaptionsRenderRankPeersAndOrdinal()
    {
        // The per-row caption renders the captured detail — pumbility rank, peer standing,
        // folder-debut ordinal — not generic text. The retired title-progress flag is set on the
        // change and its detail is populated, to prove neither reaches the caption any more.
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
        // Owner call (2026-07-05, reversing the earlier grade-accent decision): with
        // two mixes running in parallel, the stripe identifies the MIX at a glance —
        // grades already color every row via their emojis.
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
        // Folder lamps arrive ON the captured event and render as a banner band between
        // separators — the loudest thing on the card short of the header.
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
        // A flagged pass outranks a higher-level unflagged one for the art slots, its
        // song name is bold, and the flag renders as a named subtext caption — not a
        // bare glyph squeezed into the title line.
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
        // Owner call: the folder line is reserved before scores fill in, so a card packed
        // with notable rows still ends with it — the scores overflow to the count line.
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
    [Trait("Verifies", "CARD-015")]
    public async Task ACrossMixReclearGetsAnAsteriskAndAFootnote()
    {
        // A new pass on a chart the player already cleared in another mix is a reclear: its
        // compact row gets a trailing asterisk and the footer explains it. A genuine
        // first-clear in the same batch stays unmarked. Higher unflagged charts take the promoted
        // art rows, so the two reclear candidates render in the compact "More scores" bucket.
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
        // The cross-mix clear must be a genuine pass — a broken (failed) attempt in the other
        // mix leaves the new pass unmarked, and with nothing marked the footnote stays off.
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
        // "Any other mix" includes legacy XX: a non-broken XX clear of the same chart marks the
        // new Phoenix 2 pass as a reclear, matching the tier list's cross-mix pass semantics.
        // Higher unflagged charts take the promoted art rows, so the reclear renders compact.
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
        // A reclear that is also flagged leads as an art row with a bold song link; the escaped
        // asterisk trails the closed bold instead of merging into it.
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
    [Trait("Verifies", "CMTY-012")]
    [Trait("Verifies", "CMTY-013")]
    public async Task UserUpdatedJoinsWorldAndCountryWhenPublic()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: "USA", IsPublic: true)));

        ctx.Mediator.Verify(m => m.Send(
            It.Is<JoinCommunityCommand>(j => (string)j.CommunityName == "World" && j.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(
            It.Is<JoinCommunityCommand>(j => (string)j.CommunityName == "USA" && j.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMTY-012")]
    public async Task UserUpdatedLeavesWorldWhenNoLongerPublic()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCommunityExists("World");

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: null, IsPublic: false)));

        ctx.Mediator.Verify(m => m.Send(
            It.Is<LeaveCommunityCommand>(l => (string)l.CommunityName == "World" && l.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMTY-012")]
    public async Task UserUpdatedSkipsLeaveWhenWorldDoesNotExist()
    {
        // A fresh database has no World community — leaving it must be a no-op, not a throw.
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: null, IsPublic: false)));

        ctx.Mediator.Verify(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMTY-014")]
    public async Task UserUpdatedCreatesWorldCommunityOnFirstJoin()
    {
        // Nothing seeds system communities — they create themselves: public, regional, unowned.
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: null, IsPublic: true)));

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => (string)comm.Name == "World" && comm.IsRegional
                                     && comm.PrivacyType == CommunityPrivacyType.Public
                                     && comm.OwnerId == Guid.Empty),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(
            It.Is<JoinCommunityCommand>(j => (string)j.CommunityName == "World" && j.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CMTY-014")]
    public async Task UserUpdatedCreatesCountryCommunityOnFirstJoin()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCommunityExists("World");

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: "Peru", IsPublic: true)));

        ctx.Communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => (string)comm.Name == "Peru" && comm.IsRegional),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(
            It.Is<JoinCommunityCommand>(j => (string)j.CommunityName == "Peru" && j.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CMTY-014")]
    public async Task UserUpdatedDoesNotRecreateExistingSystemCommunities()
    {
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCommunityExists("World");
        ctx.GivenCommunityExists("Peru");

        await ctx.Saga.Consume(BuildContext(new UserUpdatedEvent(userId, Country: "Peru", IsPublic: true)));

        ctx.Communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PhoenixRecordsForACommunityThatDoesNotExistIsAnEmptyBoard()
    {
        // The chart leaderboard reads the World community on every open, and World seeds itself
        // on first join rather than in a migration — so it is absent on a fresh database. Throwing
        // there kills the Blazor circuit the read happens inside, taking the whole page with it
        // instead of leaving one empty panel.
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

    [Fact]
    public async Task PhoenixRecordsForACommunityReadsItsMembersScores()
    {
        // The other half of the pair: a community that IS there still reaches the ledger, so the
        // null guard above cannot pass by returning empty for everyone.
        var ctx = new HandlerContext();
        var member = Guid.NewGuid();
        var chartId = Guid.NewGuid();
        var community = new Community(Name.From("Murlocs"), Guid.Empty, CommunityPrivacyType.Public,
            new[] { member }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        ctx.Communities.Setup(c => c.GetCommunityByName(It.Is<Name>(n => (string)n == "Murlocs"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
        ctx.Scores.Setup(s => s.GetPhoenixScores(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), chartId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new UserPhoenixScore(member, chartId, Name.From("MURLOC"), 994_000, null, false) });

        var result = await ctx.Saga.Handle(
            new GetPhoenixRecordsForCommunityQuery("Murlocs", chartId, MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Single(result);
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

    // ── members as a viewer sees them ────────────────────────────────────────────────────────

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

    /// <summary>
    ///     A private roster is for members, and to everyone else the community answers exactly
    ///     as an unknown name does — the same null — so an API filter cannot be used to probe
    ///     which private community names exist.
    /// </summary>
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

        public HandlerContext(Guid? currentUserId = null, bool isLoggedIn = true)
        {
            var id = currentUserId ?? Guid.NewGuid();
            CurrentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(id).Build());
            CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(isLoggedIn);
            // Identity localizer: English key back regardless of culture, so text
            // assertions stay culture-independent.
            Localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>()))
                .Returns((string? _, string key) => key);
            Localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string? _, string key, object[] args) => string.Format(key, args));
            Communities.Setup(c => c.GetCommunities(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
            // Cross-mix reclear reads default to empty — no other-mix passes unless a test says
            // so. The event mix's own best scores are set later by GivenScoreAnnouncementLookups,
            // whose exact-mix setup wins over this one.
            Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Scores.Setup(s => s.GetBestXXAttempts(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
            // Default competitive levels of 0 leave the weekly gate wide open (threshold −5);
            // tests exercising the gate raise them with GivenCompetitive.
            PlayerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(Stats(0, 0));
            Saga = new CommunitySaga(CurrentUser.Object, Communities.Object, Bot.Object, Users.Object,
                Charts.Object, Scores.Object, Mediator.Object, PlayerStats.Object, DateTime.Object,
                Localizer.Object, Bus.Object);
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
            Scores.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>()))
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
            Scores.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>()))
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

        // The snapshot's render-time side reads: weekly placements and co-op difficulty
        // ratings both default to empty.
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

        // Non-broken best scores the player holds in another (Phoenix-family) mix — the seam a
        // cross-mix reclear is detected through.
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
