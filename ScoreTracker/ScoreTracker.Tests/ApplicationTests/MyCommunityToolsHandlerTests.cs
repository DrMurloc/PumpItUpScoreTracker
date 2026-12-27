using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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

public sealed class MyCommunityToolsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid MyId = Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75");
    private static readonly Guid AdminId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    private readonly List<Tool> _all = new();
    private readonly List<ToolShareRecord> _connections = new();
    private readonly Dictionary<Guid, int> _players = new();
    private readonly HashSet<Guid> _unlinked = new();
    private readonly Dictionary<Guid, User> _makers = new();
    private bool _isSharing = true;
    private Guid _me = MyId;

    private Task<MyCommunityTools> Asked()
    {
        var tools = new Mock<IToolRepository>();
        tools.Setup(t => t.GetAllTools(It.IsAny<CancellationToken>())).ReturnsAsync(_all);
        tools.Setup(t => t.GetSharesForUser(_me, It.IsAny<CancellationToken>())).ReturnsAsync(_connections);
        tools.Setup(t => t.GetToolsReaching(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new ToolsReaching(
            _connections.Select(c => c.ToolId).ToArray(),
            _isSharing ? _all.Where(t => t is { AcceptsAllToolsShare: true, RequiresExplicitShare: false, Kind: ToolKind.Integrated })
                .Select(t => new PooledTool(t.Id, t.OwnerUserId)).ToArray() : Array.Empty<PooledTool>()) { SharesWithAllTools = _isSharing });
        tools.Setup(t => t.CountPlayersOf(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(_players);

        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), ToolReach.DiscordProvider, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, string _, CancellationToken _) => ids.Where(id => !_unlinked.Contains(id)).ToDictionary(id => id, id => $"{id:N}"));
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => _makers[id]).ToArray());

        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(Player(_me, "NIGHTJAR"));
        return new ToolAccessSaga(tools.Object, users.Object, currentUser.Object, FakeDateTime.At(Now).Object, new ToolReach(tools.Object, users.Object))
            .Handle(new GetMyCommunityToolsQuery(), CancellationToken.None);
    }

    private static User Player(Guid id, string name) => new(id, Name.From(name), true, null, new Uri("https://example.invalid/a.png"), null);

    private Tool Add(string name, ToolVisibility visibility = ToolVisibility.Private, string maker = "KAIJU7", Guid? makerId = null, ToolKind kind = ToolKind.Integrated, WebhookMode mode = WebhookMode.None, bool isPooled = true)
    {
        var owner = makerId ?? Guid.NewGuid();
        _makers[owner] = Player(owner, maker);
        var tool = Tool.Rehydrate(Guid.NewGuid(), owner, Name.From(name), $"Words about {name}", new Uri($"https://{name.Length}.example/{Uri.EscapeDataString(name)}"), visibility, isPooled, mode,
            mode == WebhookMode.None ? null : new Uri("https://hooks.example/in"), Array.Empty<ScoreTracker.SharedKernel.Enums.MixEnum>(), Now.AddDays(-90), null, null, null,
            new Uri($"https://github.com/example/{Uri.EscapeDataString(name)}"), "example", Now.AddDays(-90), kind);
        _all.Add(tool);
        return tool;
    }

    private void Connect(Tool tool, int daysAgo) => _connections.Add(new ToolShareRecord(tool.Id, _me, ShareSource.Direct, Now.AddDays(-daysAgo)));

    [Theory]
    [InlineData(ToolVisibility.Private, true)]
    [InlineData(ToolVisibility.Private, false)]
    [InlineData(ToolVisibility.PendingApproval, true)]
    [InlineData(ToolVisibility.PendingApproval, false)]
    [InlineData(ToolVisibility.Rejected, true)]
    [InlineData(ToolVisibility.Rejected, false)]
    [Trait("Verifies", "TOOLDIR-005")]
    public async Task AToolNobodyHasApprovedAnswersItsNameAndItsMakerAndNoneOfItsOwnWords(ToolVisibility visibility, bool isConnected)
    {
        var hidden = Add("Rival Tally", visibility, "WOLFGAIT");
        var listed = Add("Combo Coach", ToolVisibility.Public, "Narae");
        if (isConnected) Connect(hidden, 4);

        var answer = await Asked();
        var sent = JsonSerializer.Serialize(answer);

        var tool = answer.ReadingMe.Single(t => t.Id == hidden.Id);
        Assert.Equal(("Rival Tally", "WOLFGAIT", null), (tool.Name, tool.MakerName, tool.Listing));
        Assert.DoesNotContain(hidden.Description!, sent);
        Assert.DoesNotContain("Rival%20Tally", sent);
        Assert.Equal(new ToolListing(ToolKind.Integrated, "Words about Combo Coach", listed.Url!.ToString(), listed.RepositoryUrl!.ToString()), answer.ReadingMe.Single(t => t.Id == listed.Id).Listing);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-003")]
    public async Task AToolReachedBothWaysIsConnectedDirectlyAndMyOwnToolsAreLeftOut()
    {
        var both = Add("Step Stats", ToolVisibility.Public);
        var pooled = Add("Score Bot");
        var mine = Add("Arrow Almanac", makerId: MyId);
        Connect(both, 41);
        Connect(mine, 90);

        var answer = await Asked();

        Assert.True(answer.SharesWithAllTools);
        Assert.Equal(new (Guid, DateTimeOffset?)[] { (both.Id, Now.AddDays(-41)), (pooled.Id, null) }, answer.ReadingMe.Select(t => (t.Id, t.ConnectedAt)));
        Assert.Empty(answer.Others);
        Assert.Equal(1, answer.MadeByMe);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-004")]
    public async Task TheOthersAreTheListedToolsThatMayTakePlayersMostPlayersFirst()
    {
        _isSharing = false;
        var few = Add("Score Cards", ToolVisibility.Public);
        var many = Add("Folder Counter", ToolVisibility.Public);
        var site = Add("Chart Digger", ToolVisibility.Public, kind: ToolKind.ListingOnly);
        var unlinked = Add("Pad Log", ToolVisibility.Public);
        var connected = Add("Step Stats", ToolVisibility.Public);
        Add("Set Planner", ToolVisibility.PendingApproval);
        _unlinked.Add(unlinked.OwnerUserId);
        Connect(connected, 3);
        _players[few.Id] = 14;
        _players[many.Id] = 1_113;

        var answer = await Asked();

        Assert.Equal(new (Guid, int?)[] { (many.Id, 1_113), (few.Id, 14), (site.Id, 0) }, answer.Others.Select(t => (t.Id, t.Players)));
        Assert.Equal(new[] { connected.Id }, answer.ReadingMe.Select(t => t.Id));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-006")]
    public async Task MyOwnListedToolIsAmongTheOthersAndSaysItIsMine()
    {
        var mine = Add("Arrow Almanac", ToolVisibility.Public, makerId: MyId);
        Connect(mine, 90);

        var answer = await Asked();

        Assert.Equal((mine.Id, true), answer.Others.Select(t => (t.Id, t.IsMine)).Single());
        Assert.Empty(answer.ReadingMe);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-002")]
    public async Task OnlyTheMaintainerIsToldHowManyToolsWait()
    {
        Add("Set Planner", ToolVisibility.PendingApproval);
        Add("Pad Finder", ToolVisibility.PendingApproval);
        Add("Score Bot");

        Assert.Equal(0, (await Asked()).AwaitingReview);
        _me = AdminId;
        Assert.Equal(2, (await Asked()).AwaitingReview);
    }
}
