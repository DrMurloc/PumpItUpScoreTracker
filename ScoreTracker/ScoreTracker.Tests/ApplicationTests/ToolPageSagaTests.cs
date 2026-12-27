using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ToolPageSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 30, 0, TimeSpan.Zero);
    private static readonly Guid ToolId = Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3");
    private static readonly Guid MakerId = Guid.Parse("c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271");
    private static readonly Guid AdminId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    private readonly Mock<IToolActivityRepository> _activity = new();
    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IToolKeyRepository> _keys = new();
    private readonly Mock<IToolPageRepository> _pages = new();
    private readonly Mock<IToolRepository> _tools = new();
    private readonly Mock<IUserReader> _users = new();

    public ToolPageSagaTests()
    {
        SignedInAs(MakerId);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Tool.Create(ToolId, MakerId, Name.From("Arrow Almanac"), Now.AddMonths(-4)));
        _tools.Setup(t => t.GetReadablePlayerIds(ToolId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { MakerId });
        _tools.Setup(t => t.CountPlayersOf(new[] { ToolId }, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, int> { [ToolId] = 2 });
        _pages.Setup(p => p.GetFacts(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(new ToolPageFacts(true, "X-PIU-Scores-Token", true, true, 214));
        _pages.Setup(p => p.GetNamesOwnedBy(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ToolNameRecord>());
        _pages.Setup(p => p.GetNamesOwnedBy(MakerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ToolNameRecord(ToolId, "Arrow Almanac", ToolVisibility.Private), new ToolNameRecord(Guid.NewGuid(), "Pad Finder", ToolVisibility.Public) });
        _users.Setup(u => u.GetUser(MakerId, It.IsAny<CancellationToken>())).ReturnsAsync(Player(MakerId, "NIGHTJAR"));
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), "Discord", It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, string> { [MakerId] = "made-up" });
        _keys.Setup(k => k.GetKeys(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new ToolApiKeyRecord(Guid.NewGuid(), "production", "9f3e", Now.AddDays(-3), Now.AddYears(1), Now, null),
            new ToolApiKeyRecord(Guid.NewGuid(), "old laptop", "41ab", Now.AddDays(-9), null, Now, Now.AddDays(-1))
        });
        _keys.Setup(k => k.GetInviteCodes(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { new ToolInviteCodeRecord(Guid.NewGuid(), "The Discord", Now) });
        _activity.Setup(a => a.GetRecent(ToolId, 500, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ToolActivityRecord(Guid.NewGuid(), ToolActivityKind.KeyUsed, Now, Now, 40, "production", null, null, null, false) });
    }

    private void SignedInAs(Guid userId)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(Player(userId, "PIU69"));
    }

    private static User Player(Guid id, string name) => new(id, Name.From(name), true, null, new Uri("https://example.invalid/a.png"), null);

    private ToolPageSaga Saga => new(_pages.Object, _tools.Object, _keys.Object, _activity.Object, _users.Object, _currentUser.Object, FakeDateTime.At(Now).Object,
        new ToolReach(_tools.Object, _users.Object), new DiscordNames(_bot.Object, new MemoryCache(new MemoryCacheOptions()), NullLogger<DiscordNames>.Instance));

    private Task<ToolPageRecord?> Page() => Saga.Handle(new GetToolPageQuery(ToolId), CancellationToken.None);

    [Fact]
    [Trait("Verifies", "CONSOLE-023")]
    public async Task ItsMakerGetsTheToolItsKeysItsLinksAndWhatRanAtOnce()
    {
        var page = await Page();

        Assert.Equal(("Arrow Almanac", "NIGHTJAR", 2, true), (page!.Tool.Name, page.Tool.OwnerName, page.Tool.ConnectedPlayers, page.Tool.CanTakePlayers));
        Assert.Equal(("made-up", true, "X-PIU-Scores-Token", true, true), (page.Tool.MakerDiscordId, page.Tool.HasKeys, page.Tool.OutboundHeaderName, page.Tool.HasOutboundHeaderValue, page.Tool.HasVerificationSecret));
        Assert.Equal(new[] { "production" }, page.Keys.Select(key => key.Name));
        Assert.Equal(new[] { "The Discord" }, page.InviteLinks.Select(link => link.Note));
        Assert.Equal(40, Assert.Single(page.Activity).Count);
        Assert.Equal((214, true), (page.Clicks, page.IsMakerBanned));
        Assert.Equal(new[] { "Pad Finder" }, page.MyOtherTools.Select(tool => tool.Name));
        _tools.Verify(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    [Trait("Verifies", "INSIGHT-001")]
    public async Task SomebodyElseGetsNothingAndNothingMoreIsRead()
    {
        SignedInAs(Guid.NewGuid());

        Assert.Null(await Page());

        _keys.VerifyNoOtherCalls();
        _activity.VerifyNoOtherCalls();
        _pages.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    public async Task AToolThatDoesNotExistAnswersTheSame()
    {
        Assert.Null(await Saga.Handle(new GetToolPageQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-002")]
    [Trait("Verifies", "INSIGHT-001")]
    public async Task TheMaintainerGetsAnybodysToolWithoutToolsOfTheirOwn()
    {
        SignedInAs(AdminId);

        var page = await Page();

        Assert.Equal(("NIGHTJAR", 1), (page!.Tool.OwnerName, page.Keys.Count));
        Assert.Empty(page.MyOtherTools);
        _pages.Verify(p => p.GetNamesOwnedBy(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-023")]
    public async Task WithoutDiscordNobodyButTheMakerIsRead()
    {
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), "Discord", It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, string>());

        var page = await Page();

        Assert.Equal((0, false, null), (page!.Tool.ConnectedPlayers, page.Tool.CanTakePlayers, page.Tool.MakerDiscordId));
    }

    [Fact]
    public async Task AToolDeletedMeanwhileIsGone()
    {
        _pages.Setup(p => p.GetFacts(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync((ToolPageFacts?)null);

        Assert.Null(await Page());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    public async Task MyToolsAreMineAlone()
    {
        Assert.Equal(new[] { "Arrow Almanac", "Pad Finder" }, (await Saga.Handle(new GetMyToolNamesQuery(), CancellationToken.None)).Select(tool => tool.Name));

        SignedInAs(Guid.NewGuid());
        Assert.Empty(await Saga.Handle(new GetMyToolNamesQuery(), CancellationToken.None));
    }
}
