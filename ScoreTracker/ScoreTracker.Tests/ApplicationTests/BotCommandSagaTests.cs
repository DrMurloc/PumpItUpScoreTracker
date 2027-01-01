using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using MassTransit;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class BotCommandSagaTests
{
    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<ICommunityRepository> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IDiscordFeedSubscriptionRepository> _feeds = new();
    private readonly Mock<ILocalizedTextAccessor> _localizer = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IDiscordRoleRepository> _roleConfiguration = new();
    private readonly Mock<IDiscordRoleService> _discordRoles = new();
    private readonly Mock<IBus> _bus = new();
    private readonly Mock<IFeatureToggleReader> _toggles = new();
    private static readonly DateTimeOffset Now = new(2026, 9, 9, 12, 0, 0, TimeSpan.Zero);

    public BotCommandSagaTests()
    {
        _localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>()))
            .Returns((string? _, string key) => key);
        _localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<object[]>()))
            .Returns((string? _, string key, object[] args) => string.Format(key, args));
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
    }

    private BotCommandSaga Saga() =>
        new(_bot.Object, _communities.Object, _feeds.Object, _mediator.Object, _currentUser.Object,
            _localizer.Object, _roleConfiguration.Object, _discordRoles.Object,
            FakeDateTime.At(Now).Object, _bus.Object, NullLogger<BotCommandSaga>.Instance,
            ACommunityMap.FinderOver(_communities, _currentUser), _toggles.Object);

    private static HandleBotInteractionCommand Invoke(string[] path, Dictionary<string, string> options,
        bool canManage = false, string? userLocale = null) =>
        new(new BotInteraction(path, options, ChannelId: 100, GuildId: 200, UserId: 300,
            UserDisplayName: "Tester", InvokerCanManageChannels: canManage, UserLocale: userLocale));

    [Fact]
    [Trait("Verifies", "BOT-011")]
    public async Task CalcReturnsAScoreBreakdownCarryingGradeAndPlateTokens()
    {
        var reply = await Saga().Handle(Invoke(new[] { "calc" }, new Dictionary<string, string>
        {
            ["perfects"] = "950", ["greats"] = "40", ["goods"] = "5",
            ["bads"] = "3", ["misses"] = "2", ["combo"] = "900"
        }), CancellationToken.None);

        Assert.Null(reply.Card);
        Assert.Contains("#LETTERGRADE|", reply.Text);
        Assert.Contains("#PLATE|", reply.Text);
        Assert.Contains("Lost to Greats", reply.Text);
    }

    [Fact]
    [Trait("Verifies", "BOT-006")]
    [Trait("Verifies", "BOT-011")]
    public async Task CalcAcceptsDecimalCaloriesAndEstimatesStepsFromThem()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            var reply = await Saga().Handle(Invoke(new[] { "calc" }, new Dictionary<string, string>
            {
                ["perfects"] = "950", ["greats"] = "40", ["goods"] = "5",
                ["bads"] = "3", ["misses"] = "2", ["combo"] = "900", ["calories"] = "62.1"
            }), CancellationToken.None);

            Assert.Contains($"{1000d.ToString("N0")} Estimated Arrow Presses", reply.Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    [Trait("Verifies", "BOT-010")]
    public async Task CalcRejectsAnInvalidConfiguration()
    {
        var reply = await Saga().Handle(Invoke(new[] { "calc" }, new Dictionary<string, string>
        {
            ["perfects"] = "10", ["greats"] = "0", ["goods"] = "0",
            ["bads"] = "0", ["misses"] = "0", ["combo"] = "999"
        }), CancellationToken.None);

        Assert.Contains("invalid", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task RepliesComposeInTheLinkedAccountsSiteLanguage()
    {
        var user = new UserBuilder().WithName("alice").Build();
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { ["Culture"] = "ko-KR" });

        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>()), CancellationToken.None);

        _localizer.Verify(l => l.Get("ko-KR", "Give a song name."), Times.Once);
        _currentUser.Verify(u => u.SetScopedUser(user), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task AnUnlinkedInvokerGetsEnglishReplies()
    {
        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>()), CancellationToken.None);

        _localizer.Verify(l => l.Get(null, "Give a song name."), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task AnAccountWithNoSavedLanguageFollowsItsDiscordClient()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithName("alice").Build());

        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>(), userLocale: "es-ES"),
            CancellationToken.None);

        _localizer.Verify(l => l.Get("es-ES", "Give a song name."), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task AnUnlinkedInvokerStillGetsTheirDiscordClientsLanguage()
    {
        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>(), userLocale: "ja-JP"),
            CancellationToken.None);

        _localizer.Verify(l => l.Get("ja-JP", "Give a song name."), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task ASavedLanguageOutranksTheDiscordClient()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithName("alice").Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { ["Culture"] = "ko-KR" });

        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>(), userLocale: "es-ES"),
            CancellationToken.None);

        _localizer.Verify(l => l.Get("ko-KR", "Give a song name."), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BOT-007")]
    public async Task ADiscordLocaleWeCannotPlaceFallsBackToEnglish()
    {
        await Saga().Handle(Invoke(new[] { "chart" }, new Dictionary<string, string>(), userLocale: "de-DE"),
            CancellationToken.None);

        _localizer.Verify(l => l.Get(null, "Give a song name."), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BOT-004")]
    [Trait("Verifies", "FEEDS-002")]
    public async Task RegisteringAFeedWithoutManageChannelsIsDenied()
    {
        var reply = await Saga().Handle(Invoke(new[] { "register", "weekly" },
            new Dictionary<string, string> { ["mix"] = "Phoenix2" }), CancellationToken.None);

        Assert.Contains("Manage Channels", reply.Text);
        _feeds.Verify(f => f.Register(It.IsAny<ulong>(), It.IsAny<DiscordFeedKind>(), It.IsAny<MixEnum>(),
            It.IsAny<ulong?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-002")]
    public async Task RegisteringAFeedTheBotCannotPostToFailsUpFront()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var reply = await Saga().Handle(Invoke(new[] { "register", "weekly" },
            new Dictionary<string, string> { ["mix"] = "Phoenix2" }, canManage: true), CancellationToken.None);

        Assert.Contains("permission", reply.Text, StringComparison.OrdinalIgnoreCase);
        _feeds.Verify(f => f.Register(It.IsAny<ulong>(), It.IsAny<DiscordFeedKind>(), It.IsAny<MixEnum>(),
            It.IsAny<ulong?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-001")]
    [Trait("Verifies", "FEEDS-003")]
    public async Task RegisteringTheWeeklyFeedPersistsTheSubscriptionForTheChosenMix()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var reply = await Saga().Handle(Invoke(new[] { "register", "weekly" },
            new Dictionary<string, string> { ["mix"] = "Phoenix2" }, canManage: true), CancellationToken.None);

        Assert.Contains("Weekly Charts", reply.Text);
        Assert.Contains("Phoenix 2", reply.Text);
        _feeds.Verify(f => f.Register(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2, 300, null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-001")]
    public async Task RegisteringTheRiseArcadeWeeklyFeedPersistsItForRiseArcade()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Saga().Handle(Invoke(new[] { "register", "weekly" },
            new Dictionary<string, string> { ["mix"] = "RiseArcade" }, canManage: true), CancellationToken.None);

        _feeds.Verify(f => f.Register(100, DiscordFeedKind.WeeklyCharts, MixEnum.RiseArcade, 300, null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-008")]
    public async Task FeedsListsPhoenix2BeforeRiseWithinAFeed()
    {
        _feeds.Setup(f => f.GetForChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.RiseArcade),
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.Rise),
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2)
            });
        _communities.Setup(c => c.GetChannelCommunities(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChannelCommunityInfo>());

        var reply = await Saga().Handle(Invoke(new[] { "feeds" }, new Dictionary<string, string>()),
            CancellationToken.None);

        var text = CardText(reply.Card!);
        var phoenix2 = text.IndexOf("**Phoenix 2**", StringComparison.Ordinal);
        var rise = text.IndexOf("**Rise**", StringComparison.Ordinal);
        var riseArcade = text.IndexOf("**Rise Arcade**", StringComparison.Ordinal);
        Assert.True(phoenix2 >= 0 && phoenix2 < rise && rise < riseArcade, text);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-003")]
    [Trait("Verifies", "FEEDS-009")]
    public async Task RegisteringAFeedWithALanguageStoresItAndConfirmsInThatLanguage()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Saga().Handle(Invoke(new[] { "register", "weekly" },
                new Dictionary<string, string> { ["mix"] = "Phoenix2", ["language"] = "ko-KR" }, canManage: true),
            CancellationToken.None);

        _feeds.Verify(f => f.Register(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2, 300, "ko-KR",
            It.IsAny<CancellationToken>()), Times.Once);
        _localizer.Verify(l => l.Get("ko-KR", It.IsAny<string>(), It.IsAny<object[]>()), Times.AtLeastOnce);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-001")]
    public async Task AnUnknownLanguageChoiceFallsBackToTheEnglishDefault()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Saga().Handle(Invoke(new[] { "register", "daily" },
                new Dictionary<string, string> { ["mix"] = "Phoenix", ["language"] = "xx-YY" }, canManage: true),
            CancellationToken.None);

        _feeds.Verify(f => f.Register(100, DiscordFeedKind.DailyStep, MixEnum.Phoenix, 300, null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-005")]
    public async Task RegisteringACommunityDispatchesTheAddChannelCommand()
    {
        _bot.Setup(b => b.CanPostToChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var reply = await Saga().Handle(Invoke(new[] { "register", "community" },
            new Dictionary<string, string> { ["name"] = "SoCal Pump", ["language"] = "ja-JP" }, canManage: true),
            CancellationToken.None);

        Assert.Contains("registered", reply.Text, StringComparison.OrdinalIgnoreCase);
        _mediator.Verify(m => m.Send(It.Is<AddDiscordChannelToCommunityCommand>(
            c => c.ChannelId == 100 && (string)c.CommunityName! == "SoCal Pump" && c.Culture == "ja-JP"),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-007")]
    public async Task UnregisteringAFeedRemovesTheSubscription()
    {
        _feeds.Setup(f => f.Unregister(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2,
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var reply = await Saga().Handle(Invoke(new[] { "unregister" },
            new Dictionary<string, string> { ["feed"] = "feed:WeeklyCharts:Phoenix2" }, canManage: true),
            CancellationToken.None);

        Assert.Contains("Removed", reply.Text);
        _feeds.Verify(f => f.Unregister(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-008")]
    public async Task FeedsListsNothingWhenTheChannelHasNoRegistrations()
    {
        _feeds.Setup(f => f.GetForChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DiscordFeedSubscriptionRecord>());
        _communities.Setup(c => c.GetChannelCommunities(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChannelCommunityInfo>());

        var reply = await Saga().Handle(Invoke(new[] { "feeds" }, new Dictionary<string, string>()),
            CancellationToken.None);

        Assert.Null(reply.Card);
        Assert.Contains("isn't registered", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-008")]
    public async Task FeedsRendersACardListingEachRegistration()
    {
        _feeds.Setup(f => f.GetForChannel(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.DailyStep, MixEnum.Phoenix2, "pt-BR"),
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2),
                new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix)
            });
        _communities.Setup(c => c.GetChannelCommunities(It.IsAny<ulong>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChannelCommunityInfo(Name.From("SoCal Pump"), false) });

        var reply = await Saga().Handle(Invoke(new[] { "feeds" }, new Dictionary<string, string>()),
            CancellationToken.None);

        Assert.Equal(("### This channel receives", "Remove one with /piu unregister"),
            (reply.Card!.Header!.Markdown, reply.Card.Footer));
        Assert.Equal(new[]
        {
            "📅 Weekly Charts — **Phoenix**", "📅 Weekly Charts — **Phoenix 2**",
            "☀️ Daily Step — **Phoenix 2** · Português", "👥 Community — **SoCal Pump**"
        }, Assert.Single(reply.Card.Blocks.OfType<RichBotText>()).Markdown.Split('\n'));
    }

    [Fact]
    [Trait("Verifies", "FEEDS-007")]
    public async Task UnregisteringACommunityDispatchesTheRemoveCommand()
    {
        var reply = await Saga().Handle(Invoke(new[] { "unregister" },
            new Dictionary<string, string> { ["feed"] = "community:SoCal Pump" }, canManage: true),
            CancellationToken.None);

        Assert.Contains("Removed", reply.Text);
        _mediator.Verify(m => m.Send(It.Is<RemoveDiscordChannelFromCommunityCommand>(
            c => (string)c.CommunityName == "SoCal Pump" && c.ChannelId == 100), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-006")]
    public async Task CommunityNameAutocompleteFiltersPublicCommunities()
    {
        _communities.Setup(c => c.GetPublicCommunities(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityOverviewRecord(Name.From("SoCal Pump"), CommunityPrivacyType.Public, 5, false, Guid.NewGuid()),
                new CommunityOverviewRecord(Name.From("NorCal"), CommunityPrivacyType.Public, 3, false, Guid.NewGuid())
            });

        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "register", "community" }, "name", "so",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

        Assert.Single(choices);
        Assert.Equal("SoCal Pump", choices[0].Value);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-007")]
    public async Task FeedAutocompleteListsThisChannelsRegistrations()
    {
        _feeds.Setup(f => f.GetForChannel(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new DiscordFeedSubscriptionRecord(100, DiscordFeedKind.WeeklyCharts, MixEnum.Phoenix2) });
        _communities.Setup(c => c.GetChannelCommunities(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChannelCommunityInfo(Name.From("SoCal Pump"), false) });

        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "unregister" }, "feed", "",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 100, GuildId: 3)), CancellationToken.None);

        Assert.Equal(2, choices.Count);
        Assert.Contains(choices, c => c.Value == "feed:WeeklyCharts:Phoenix2");
        Assert.Contains(choices, c => c.Value == "community:SoCal Pump");
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-012")]
    public async Task PresetAutocompleteListsSavedSettingsForALinkedUser()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new SavedRandomizerSettings(Name.From("Bracket Warmup"), new RandomSettings(), MixEnum.Phoenix2)
            }.AsEnumerable());

        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "random" }, "preset", "brac",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

        Assert.Single(choices);
        Assert.Equal("Bracket Warmup", choices[0].Value);
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-012")]
    public async Task PresetAutocompleteReturnsNothingForAnUnlinkedUser()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "random" }, "preset", "b",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

        Assert.Empty(choices);
    }

    [Fact]
    public async Task AutocompleteReturnsEmptyForAnUnhandledOption()
    {
        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "calc" }, "perfects", "9",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

        Assert.Empty(choices);
    }

    private static Chart[] SampleCharts() => new Chart[]
    {
        new ChartBuilder().WithSongName("Ugly Dee").WithArtist("Banya").WithType(ChartType.Single)
            .WithLevel(20).WithMix(MixEnum.Phoenix2),
        new ChartBuilder().WithSongName("Ugly Dee").WithArtist("Banya").WithType(ChartType.Double)
            .WithLevel(21).WithMix(MixEnum.Phoenix2),
        new ChartBuilder().WithSongName("Bad Apple").WithArtist("Masayoshi").WithType(ChartType.Single)
            .WithLevel(17).WithMix(MixEnum.Phoenix2)
    };

    [Fact]
    [Trait("Verifies", "BOT-014")]
    public async Task ChartLookupRendersACardWithEveryDifficultyOfTheMatchedSong()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleCharts());

        var reply = await Saga().Handle(Invoke(new[] { "chart" },
            new Dictionary<string, string> { ["song"] = "Ugly Dee", ["mix"] = "Phoenix2" }), CancellationToken.None);

        Assert.NotNull(reply.Card);
        Assert.Contains("Ugly Dee", reply.Card!.Header!.Markdown);
        var rows = EmojiTokens.WithoutTheCharts(reply.Card.Blocks.OfType<RichBotText>().First().Markdown);
        Assert.Contains("#DIFFICULTY|S20#", rows);
        Assert.Contains("#DIFFICULTY|D21#", rows);
        Assert.Contains("/Chart/", rows);
        Assert.DoesNotContain("Bad Apple", rows);
    }

    [Fact]
    [Trait("Verifies", "BOT-014")]
    public async Task ChartLookupRepliesNotFoundWhenNoSongMatches()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleCharts());

        var reply = await Saga().Handle(Invoke(new[] { "chart" },
            new Dictionary<string, string> { ["song"] = "Nonexistent" }), CancellationToken.None);

        Assert.Null(reply.Card);
        Assert.Contains("No chart found", reply.Text);
    }

    private static string CardText(RichBotMessage card) =>
        string.Join("\n", new[] { card.Header?.Markdown, card.Footer }
            .Concat(card.Blocks.Select(b => b switch
            {
                RichBotText t => t.Markdown,
                RichBotSection s => s.Markdown,
                _ => string.Empty
            }))
            .Where(x => x != null));

    [Fact]
    [Trait("Verifies", "BOT-012")]
    public async Task SongAutocompleteReturnsOneEntryPerMatchingChartKeyedByChartId()
    {
        var charts = SampleCharts();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);

        var choices = await Saga().Handle(new GetBotAutocompleteQuery(
            new BotAutocompleteRequest(new[] { "chart" }, "song", "ug",
                new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

        Assert.Equal(2, choices.Count);
        Assert.All(choices, c => Assert.Contains("Ugly Dee", c.Name));
        Assert.Contains(choices, c => c.Value == charts[0].Id.ToString());
    }

    [Fact]
    [Trait("Verifies", "BOT-013")]
    [Trait("Verifies", "SIMILAR-005")]
    public async Task ChartDetailCardShowsTheBreakdownSkillsAndSimilarCharts()
    {
        var target = new ChartBuilder().WithId(new Guid("00000000-0000-0000-0000-0000000000d1"))
            .WithSongName("District 1").WithArtist("SHK").WithType(ChartType.Single).WithLevel(21)
            .WithMix(MixEnum.Phoenix2).Build();
        var neighbor = new ChartBuilder().WithId(new Guid("00000000-0000-0000-0000-0000000000d2"))
            .WithSongName("Vacuum").WithType(ChartType.Double).WithLevel(19).WithMix(MixEnum.Phoenix2).Build();
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { target, neighbor });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [target.Id] = 21.4 });
        _mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ScoreTracker.Domain.Records.SongTierListEntry(Name.From("Pass Count"), target.Id,
                    TierListCategory.Medium, 0)
            }.AsEnumerable());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysisQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepAnalysisRecord(new[] { "run", "twist_90" },
                new Dictionary<string, decimal>(), null, null, null, null, null));
        _mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartSimilarityRecord(neighbor.Id, 0.82, 0.9, 0.6, Array.Empty<ChartSharedBadgeRecord>())
            });

        var reply = await Saga().Handle(Invoke(new[] { "chart" },
            new Dictionary<string, string> { ["song"] = target.Id.ToString(), ["mix"] = "Phoenix2" }),
            CancellationToken.None);

        Assert.NotNull(reply.Card);
        var text = CardText(reply.Card!);
        Assert.Contains("District 1", text);
        Assert.Contains("Scoring level", text);
        Assert.Contains("Pass **Medium**", text);
        Assert.Contains("Run", text);
        Assert.Contains("Twist 90", text);
        Assert.Contains("Similar charts", text);
        Assert.Contains("Vacuum", text);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-005")]
    [Trait("Verifies", "RANDAPI-010")]
    public async Task RandomDrawRendersACardWithVideoLinksForTheDrawnCharts()
    {
        var charts = SampleCharts();
        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.Randomizer.Contracts.Queries.DrawRandomChartsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Take(2).ToArray());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartVideoInformation(charts[0].Id, new Uri("https://youtu.be/abc"), Name.From("A Channel"))
            }.AsEnumerable());

        var reply = await Saga().Handle(Invoke(new[] { "random" },
            new Dictionary<string, string> { ["count"] = "2", ["type"] = "Single", ["mix"] = "Phoenix2" }),
            CancellationToken.None);

        Assert.NotNull(reply.Card);
        Assert.Contains("Drew 2", reply.Card!.Header!.Markdown);
        Assert.Contains("[Video]", CardText(reply.Card));
    }

    [Fact]
    [Trait("Verifies", "BOT-004")]
    [Trait("Verifies", "RANDAPI-011")]
    public async Task RandomPresetNudgesAnUnlinkedUserToConnectDiscord()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var reply = await Saga().Handle(Invoke(new[] { "random" },
            new Dictionary<string, string> { ["preset"] = "Bracket Warmup" }), CancellationToken.None);

        Assert.Null(reply.Card);
        Assert.Contains("Link your Discord account", reply.Text);
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-011")]
    [Trait("Verifies", "DRAWSET-001")]
    public async Task APresetDealsItsPlanForWhoeverHasTheNewRandomizer()
    {
        var mix = TwoBucketsOf("Quarterfinals", MixEnum.Phoenix2, out var preset);
        HasPresets(preset);

        var reply = await Run("random", "Phoenix", ("preset", " quarterfinals "));

        var drawn = reply.Card!.Blocks.OfType<RichBotSection>().Select(row => row.Markdown).ToArray();
        Assert.Equal(6, drawn.Length);
        Assert.Equal(2, drawn.Count(row => row.Contains("Odin")));
        Assert.Equal("### Drew 6 — Quarterfinals\n-# Your saved randomizer settings", reply.Card.Header.Markdown);
        Assert.StartsWith("#MIX|Phoenix2#", reply.Card.Footer);
        _mediator.Verify(m => m.Send(It.Is<FindChartsQuery>(q => q.Mixes.Single() != MixEnum.Phoenix2), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.NotNull(mix);
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-011")]
    public async Task ForEverybodyElseAPresetDrawsFromItsSettingsAsBefore()
    {
        TwoBucketsOf("Quarterfinals", MixEnum.Phoenix2, out var preset);
        HasPresets(preset);
        _toggles.Setup(t => t.IsOnFor(FeatureToggle.Randomizer, It.IsAny<User?>())).Returns(false);
        _mediator.Setup(m => m.Send(It.Is<DrawRandomChartsQuery>(q => q.Mix == MixEnum.Phoenix2 && q.Settings == preset.Settings),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { ChartOn(MixEnum.Phoenix2, "Conflict", ChartType.Single, 12) });

        var reply = await Run("random", null, ("preset", "Quarterfinals"));

        Assert.Contains("[Conflict]", Assert.Single(reply.Card!.Blocks.OfType<RichBotSection>()).Markdown);
        _mediator.Verify(m => m.Send(It.IsAny<DealDrawQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-011")]
    public async Task APresetWhosePlanFindsNoChartSaysSo()
    {
        TwoBucketsOf("Quarterfinals", MixEnum.Phoenix2, out var preset);
        HasPresets(preset with { Plan = DrawPlan.From([DrawBucket.From(1, 3, "level = S29")]) });

        Assert.Equal("\"Quarterfinals\" didn't match any charts right now.",
            (await Run("random", null, ("preset", "Quarterfinals"))).Text);
        Assert.Equal("You don't have a saved preset called \"Semifinals\".",
            (await Run("random", null, ("preset", "Semifinals"))).Text);
    }

    [Theory]
    [InlineData("Finals (Phoenix)", MixEnum.Phoenix)]
    [InlineData("finals (phoenix 2)", MixEnum.Phoenix2)]
    [InlineData("Finals", MixEnum.Phoenix2)]
    [Trait("Verifies", "RANDAPI-011")]
    [Trait("Verifies", "RANDAPI-012")]
    public async Task ANameOnTwoMixesDealsTheOneThatWasPicked(string picked, MixEnum mix)
    {
        TwoBucketsOf("Finals", MixEnum.Phoenix2, out var newer);
        HasPresets(newer with { Mix = MixEnum.Phoenix }, newer);

        await Run("random", null, ("preset", picked));

        _mediator.Verify(m => m.Send(It.Is<DealDrawQuery>(q => q.Draw.Mix == mix), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-012")]
    public async Task ANameOnTwoMixesIsOfferedOnceForEachTheNewestFirst()
    {
        TwoBucketsOf("Finals", MixEnum.Phoenix, out var finals);
        var longest = new string('a', 120);
        HasPresets(finals, finals with { SettingsName = "Stamina" }, finals with { Mix = MixEnum.Phoenix2 },
            finals with { SettingsName = longest }, finals with { SettingsName = longest, Mix = MixEnum.Rise });

        Assert.Equal(["Finals (Phoenix 2)", "Finals (Phoenix)"], await PresetsOffered("fin"));
        Assert.Equal([new string('a', 93) + " (Rise)", new string('a', 90) + " (Phoenix)"], await PresetsOffered("aaa"));
        Assert.Equal(5, (await PresetsOffered(" ")).Length);
    }

    private async Task<string[]> PresetsOffered(string typed)
    {
        var choices = await Saga().Handle(new GetBotAutocompleteQuery(new BotAutocompleteRequest(new[] { "random" },
            "preset", typed, new Dictionary<string, string>(), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);
        Assert.All(choices, choice => Assert.Equal(choice.Name, choice.Value));
        Assert.All(choices, choice => Assert.InRange(choice.Name.Length, 1, 100));
        return choices.Select(choice => choice.Name).ToArray();
    }

    private void HasPresets(params SavedRandomizerSettings[] presets)
    {
        _toggles.Setup(t => t.IsOnFor(FeatureToggle.Randomizer, It.IsNotNull<User?>())).Returns(true);
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(presets);
    }

    private AMixToFilter TwoBucketsOf(string name, MixEnum on, out SavedRandomizerSettings preset)
    {
        preset = new SavedRandomizerSettings(Name.From(name), new RandomSettings(), on, DrawPlan.From([
            DrawBucket.From(1, 2, "level between D20-D22"), DrawBucket.From(2, 4, "level between S18-S22")
        ]));
        var mix = new AMixToFilter(on).With("Odin D20", "Odin II D21", "Odin III D22", "Good Night S18", "Paradoxx S19",
            "Chimera S20", "Gargoyle S21", "Murdoch vs Otada S22");
        mix.Answers(_mediator);
        var dealer = new DealSaga(_mediator.Object, _currentUser.Object, new Dice(4), Mock.Of<IChartScoringLevelRepository>());
        _mediator.Setup(m => m.Send(It.IsAny<DealDrawQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<OpenDraw> query, CancellationToken token) => dealer.Handle((DealDrawQuery)query, token));
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mix.Answer(new FindChartsQuery(on, "", null)).Charts!);
        return mix;
    }

    [Fact]
    [Trait("Verifies", "BOT-018")]
    public async Task APresetOnXXWritesOutTheHalfDoubleItDraws()
    {
        var drawn = ChartOn(MixEnum.XX, "Conflict", ChartType.HalfDouble, 12);
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new SavedRandomizerSettings(Name.From("Bracket Warmup"), new RandomSettings(), MixEnum.XX)
            }.AsEnumerable());
        _mediator.Setup(m => m.Send(It.Is<DrawRandomChartsQuery>(q => q.Mix == MixEnum.XX),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { drawn });

        var reply = await Run("random", null, ("preset", "Bracket Warmup"));

        Assert.StartsWith("HD12 [Conflict]", Assert.Single(reply.Card!.Blocks.OfType<RichBotSection>()).Markdown);
    }

    [Fact]
    [Trait("Verifies", "BOT-004")]
    [Trait("Verifies", "BOT-015")]
    public async Task SuggestNudgesAnUnlinkedUser()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var reply = await Saga().Handle(Invoke(new[] { "suggest" },
            new Dictionary<string, string> { ["goal"] = "TitleHunt" }), CancellationToken.None);

        Assert.Null(reply.Card);
        Assert.Contains("Link your Discord account", reply.Text);
    }

    [Fact]
    [Trait("Verifies", "BOT-016")]
    public async Task SuggestRendersACardOfRecommendationsForALinkedUser()
    {
        var chartId = new Guid("00000000-0000-0000-0000-0000000000aa");
        var chart = new ChartBuilder().WithId(chartId).WithSongName("District 1").WithArtist("SHK")
            .WithType(ChartType.Single).WithLevel(21).WithMix(MixEnum.Phoenix2).Build();
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartRecommendation(Name.From("Skill Title Charts"), chartId, "A strong pick") });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });

        var reply = await Saga().Handle(Invoke(new[] { "suggest" },
            new Dictionary<string, string> { ["goal"] = "TitleHunt", ["mix"] = "Phoenix2" }), CancellationToken.None);

        Assert.NotNull(reply.Card);
        Assert.Contains("Suggested for you", reply.Card!.Header!.Markdown);
        Assert.Contains("District 1", reply.Card.Blocks.OfType<RichBotSection>().Single().Markdown);
    }

    [Fact]
    [Trait("Verifies", "BOT-016")]
    public async Task SuggestReadsPhoenix2WhenNoMixIsChosen()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());

        await Saga().Handle(Invoke(new[] { "suggest" }, new Dictionary<string, string>()), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q => q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Chart ChartOn(MixEnum mix, string song, ChartType type, int level) =>
        new ChartBuilder().WithMix(mix).WithSongName(song).WithType(type).WithLevel(level);

    private void SeedCatalog(params Chart[] charts)
    {
        var stored = new Mock<IChartRepository>();
        stored.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? _, CancellationToken _) =>
                charts.Where(c => c.Mix == mix && !c.IsGhost));
        stored.Setup(c => c.GetChartsWithGhosts(It.IsAny<MixEnum>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, DifficultyLevel? _, ChartType? _, CancellationToken _) =>
                charts.Where(c => c.Mix == mix));
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());

        var catalog = new GetChartsHandler(stored.Object);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<IEnumerable<Chart>> query, CancellationToken token) =>
                catalog.Handle((GetChartsQuery)query, token));
        var randomizer = new RandomizerSaga(stored.Object, Mock.Of<IRandomizerRepository>(), _currentUser.Object,
            Mock.Of<IScoreReader>(), Mock.Of<IRandomNumberGenerator>(), scoringLevels.Object);
        _mediator.Setup(m => m.Send(It.IsAny<DrawRandomChartsQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<IEnumerable<Chart>> query, CancellationToken token) =>
                randomizer.Handle((DrawRandomChartsQuery)query, token));
    }

    private static Dictionary<string, string> Options(string? mix, params (string Name, string Value)[] others)
    {
        var options = others.ToDictionary(o => o.Name, o => o.Value);
        if (mix != null) options["mix"] = mix;
        return options;
    }

    private Task<IReadOnlyList<BotOptionChoice>> SongsOffered(string typed, string? mix) =>
        Saga().Handle(new GetBotAutocompleteQuery(new BotAutocompleteRequest(new[] { "chart" }, "song", typed,
            Options(mix), UserId: 1, ChannelId: 2, GuildId: 3)), CancellationToken.None);

    private Task<BotReply> Run(string command, string? mix, params (string Name, string Value)[] options) =>
        Saga().Handle(Invoke(new[] { command }, Options(mix, options)), CancellationToken.None);

    private static IEnumerable<Chart> UglyDeeOn(MixEnum mix, params int[] doubles) =>
        doubles.Select(level => ChartOn(mix, "Ugly Dee", ChartTypeCategory.Double.TypeOn(mix), level))
            .Concat(new[] { 17, 10, 5, 3 }.Select(level => ChartOn(mix, "Ugly Dee", ChartType.Single, level)));

    [Theory]
    [InlineData("Rise", MixEnum.Rise, "S3, S5, S10, S17, HD4, HD21")]
    [InlineData("RiseArcade", MixEnum.RiseArcade, "S3, S5, S10, S17, D17, D18")]
    [InlineData(null, MixEnum.Phoenix2, "S3, S5, S10, S17, D17, D18")]
    [Trait("Verifies", "BOT-012")]
    public async Task ATypedSongOffersTheChosenMixsChartsAndPhoenix2sWhenNoneIsChosen(string? chosen, MixEnum mix,
        string difficulties)
    {
        var charts = UglyDeeOn(MixEnum.Rise, 21, 4)
            .Concat(UglyDeeOn(MixEnum.RiseArcade, 18, 17))
            .Concat(UglyDeeOn(MixEnum.Phoenix2, 18, 17))
            .Append(ChartOn(MixEnum.Rise, "Galactic Terminus", ChartType.HalfDouble, 22))
            .ToArray();
        SeedCatalog(charts);

        var offered = await SongsOffered("ugly dee", chosen);

        Assert.Equal(difficulties.Split(", ").Select(d => $"Ugly Dee {d}"), offered.Select(c => c.Name));
        Assert.All(offered, c => Assert.Equal(mix, charts.Single(chart => chart.Id.ToString() == c.Value).Mix));
    }

    [Fact]
    [Trait("Verifies", "BOT-013")]
    public async Task APickedRiseHalfDoubleAnswersWithItsCard()
    {
        var picked = ChartOn(MixEnum.Rise, "Ugly Dee", ChartType.HalfDouble, 21);
        var alike = ChartOn(MixEnum.Rise, "Galactic Terminus", ChartType.HalfDouble, 22);
        SeedCatalog(picked, alike);
        _mediator.Setup(m => m.Send(It.Is<GetChartScoringLevelsQuery>(q => q.Mix == MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [picked.Id] = 21 });
        _mediator.Setup(m => m.Send(It.Is<GetTierListQuery>(q => q.Mix == MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ScoreTracker.Domain.Records.SongTierListEntry(Name.From("Pass Count"), picked.Id,
                    TierListCategory.Overrated, 0)
            }.AsEnumerable());
        _mediator.Setup(m => m.Send(It.Is<GetSimilarChartsQuery>(q => q.Mix == MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartSimilarityRecord(alike.Id, 0.82, 0.9, 0.6, Array.Empty<ChartSharedBadgeRecord>())
            });

        var reply = await Run("chart", "Rise", ("song", picked.Id.ToString()));

        Assert.NotNull(reply.Card);
        Assert.Equal("### Ugly Dee — HD21\n-# Test Artist · Rise", reply.Card!.Header!.Markdown);
        Assert.Equal("#MIX|Rise# Rise · PIU Scores", reply.Card.Footer);
        Assert.EndsWith($"/Chart/{picked.Id}", Assert.Single(reply.Card.Links).Url.ToString());
        var text = CardText(reply.Card);
        Assert.Contains("(listed 21) · Pass **Overrated**", text);
        Assert.Contains("#DIFFICULTY|HD22# [Galactic Terminus]", text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "BOT-013")]
    [Trait("Verifies", "BOT-014")]
    public async Task ABpmThatChangesReadsAsItsLowestAndItsHighestOnAChartsCardAndASongs(bool picked)
    {
        var chart = ChartOn(MixEnum.Phoenix2, "Ugly Dee", ChartType.Single, 20);
        chart = chart with { Song = chart.Song with { Bpm = Bpm.From(100, 440) } };
        SeedCatalog(chart);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSimilarityRecord>());

        var reply = await Run("chart", "Phoenix2", ("song", picked ? chart.Id.ToString() : "Ugly Dee"));

        Assert.EndsWith("\n-# Test Artist · 100 ~ 440 BPM · Phoenix 2", reply.Card!.Header!.Markdown);
    }

    [Theory]
    [InlineData("Rise", MixEnum.Rise, ChartType.HalfDouble)]
    [InlineData("RiseArcade", MixEnum.RiseArcade, ChartType.Double)]
    [InlineData(null, MixEnum.Phoenix2, ChartType.Double)]
    [Trait("Verifies", "RANDAPI-009")]
    [Trait("Verifies", "RANDAPI-010")]
    public async Task DoublesAreDrawnFromTheChosenMixAndFromPhoenix2WhenNoneIsChosen(string? chosen, MixEnum mix,
        ChartType type)
    {
        var charts = new[] { MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade }
            .SelectMany(m => new[] { 13, 14, 14, 15, 16, 17 }
                .Select(level => ChartOn(m, "Conflict", ChartTypeCategory.Double.TypeOn(m), level))
                .Prepend(ChartOn(m, "Conflict", ChartType.Single, 15)))
            .ToArray();
        SeedCatalog(charts);

        var reply = await Run("random", chosen, ("type", "Double"), ("min-level", "14"), ("max-level", "16"));

        Assert.Equal($"### Drew 3 charts\n-# Doubles · levels 14–16 · {mix.GetName()}", reply.Card!.Header!.Markdown);
        var text = CardText(reply.Card);
        var drawn = charts.Where(c => text.Contains($"/Chart/{c.Id}")).ToArray();
        Assert.Equal(3, drawn.Length);
        Assert.All(drawn, c => Assert.Equal((mix, type), (c.Mix, c.Type)));
        Assert.All(drawn, c => Assert.InRange((int)c.Level, 14, 16));
    }

    [Fact]
    [Trait("Verifies", "RANDAPI-009")]
    [Trait("Verifies", "RANDAPI-010")]
    public async Task CoOpOnRiseMatchesNoChart()
    {
        SeedCatalog(UglyDeeOn(MixEnum.Rise, 21, 4)
            .Append(ChartOn(MixEnum.Phoenix2, "Conflict", ChartType.CoOp, 2)).ToArray());

        var reply = await Run("random", "Rise", ("type", "CoOp"));

        Assert.Null(reply.Card);
        Assert.Equal("No charts matched those settings.", reply.Text);
    }

    private Chart SeedASkillUpMixBesideTheSongItsNamedAfter()
    {
        Chart skillUp = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName("Galactic Terminus")
            .WithType(ChartType.Single).WithLevel(19).AsGhost();
        SeedCatalog(ChartOn(MixEnum.Rise, "Galactic Terminus", ChartType.Single, 18), skillUp,
            ChartOn(MixEnum.Rise, "Galactic Terminus", ChartType.Single, 20));
        return skillUp;
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    [Trait("Verifies", "GHOST-003")]
    public async Task ASkillUpMixIsNeitherOfferedNorFoundByChart()
    {
        var skillUp = SeedASkillUpMixBesideTheSongItsNamedAfter();

        var offered = await SongsOffered("galactic", "Rise");
        var picked = await Run("chart", "Rise", ("song", skillUp.Id.ToString()));
        var typed = await Run("chart", "Rise", ("song", "Galactic Terminus"));

        Assert.Equal(new[] { "Galactic Terminus S18", "Galactic Terminus S20" }, offered.Select(c => c.Name));
        Assert.StartsWith("No chart found", picked.Text);
        Assert.DoesNotContain("S19", CardText(typed.Card!));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    [Trait("Verifies", "GHOST-003")]
    public async Task ASkillUpMixIsNeverDrawnByRandom()
    {
        SeedASkillUpMixBesideTheSongItsNamedAfter();

        var itsLevel = await Run("random", "Rise", ("min-level", "19"), ("max-level", "19"));
        var everyLevel = await Run("random", "Rise");

        Assert.Equal("No charts matched those settings.", itsLevel.Text);
        Assert.Contains("Drew 2 charts", everyLevel.Card!.Header!.Markdown);
        Assert.DoesNotContain("S19", CardText(everyLevel.Card));
    }
}
