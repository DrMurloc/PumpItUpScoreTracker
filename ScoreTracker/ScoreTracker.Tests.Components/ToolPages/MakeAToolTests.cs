using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class MakeAToolTests : ToolPageTestBase
{
    private readonly List<CreateToolCommand> _sent = new();
    private Func<Task<Guid>> _answer = () => Task.FromResult(Id);
    private CancellationToken _stops;

    public MakeAToolTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<CreateToolCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest<Guid> asked, CancellationToken stops) =>
        {
            _stops = stops;
            _sent.Add((CreateToolCommand)asked);
            return _answer();
        });
        HasLinked("nightjar");
    }

    private void HasLinked(string? handle, bool isLinked = true) => Mediator.Setup(m => m.Send(It.IsAny<GetMyDiscordLinkQuery>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(isLinked ? new DiscordLinkRecord("123456789012345678", handle) : null);

    private IRenderedComponent<Developers> Open()
    {
        Nav.NavigateTo("/Developers?new");
        return RenderComponent<Developers>();
    }

    private async Task<IRenderedComponent<Developers>> AtItsNameAsync()
    {
        var page = Open();
        await page.Find(".mk-accept input").ChangeAsync(new ChangeEventArgs { Value = true });
        await page.Find(".mk-accept button").ClickAsync(new MouseEventArgs());
        return page;
    }

    private static Task TypeAsync(IRenderedFragment page, string box, string words) =>
        page.FindAll(".mk-form .piu-field").Single(field => field.QuerySelector(".label label")?.TextContent.StartsWith(box, StringComparison.Ordinal) == true)
            .QuerySelector(".piu-box input")!.ChangeAsync(new ChangeEventArgs { Value = words });

    private static Task CreateAsync(IRenderedFragment page) => page.Find(".mk-form > .piu-btn").ClickAsync(new MouseEventArgs());

    private static Task PickAsync(IRenderedFragment page, string kind) => page.FindAll(".mk-form .piu-card-choice").Single(card => card.TextContent.Contains(kind))
        .QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = kind });

    [Theory]
    [Trait("Verifies", "CONSOLE-007")]
    [InlineData(0, "Community Tools", "/CommunityTools")]
    [InlineData(1, "Your tools", "/Developers")]
    public async Task ItOpensOnTheRulesAloneAndGoesOnOnlyAfterTheTick(int tools, string back, string address)
    {
        if (tools > 0) ThereIs(new MadeUpTool());

        var page = Open();

        Assert.Equal("Make a tool", Text(page, "h1"));
        Assert.Equal((back, address), (Text(page, ".crumb a"), page.Find(".crumb a").GetAttribute("href")));
        Assert.Empty(page.FindAll(".mk-form"));
        Assert.True(page.Find(".mk-accept button").HasAttribute("disabled"));
        Assert.Equal("Accept the rules above to continue.", Text(page, ".mk-accept small"));
        await page.Find(".mk-accept button").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.FindAll(".mk-form"));

        await page.Find(".mk-accept input").ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.False(page.Find(".mk-accept button").HasAttribute("disabled"));
        Assert.Empty(page.FindAll(".mk-accept small"));
        await page.Find(".mk-accept input").ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.True(page.Find(".mk-accept button").HasAttribute("disabled"));

        await page.Find(".mk-accept input").ChangeAsync(new ChangeEventArgs { Value = true });
        await page.Find(".mk-accept button").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.FindAll(".mk-rules"));
        Assert.Equal("Name it, and it exists. Everything else comes after.", Text(page, ".piu-lede"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task ItAsksWhatTheToolIsWithAPictureOfEachAndPointsToTheAccountPage()
    {
        var page = await AtItsNameAsync();

        Assert.Equal(new[] { "It reads player scores", "Listing only" }, Texts(page, ".piu-card-choice > b"));
        Assert.Equal(new[] { "Needs an API key. You call the API, or PIU Scores calls you.", "Just a directory entry pointing at your site. No key, no API, no webhooks." }, Texts(page, ".piu-card-choice > p"));
        Assert.Equal(new[] { "Players", "PIU Scores", "Your tool", "Players", "Directory", "Your site" }, Texts(page, ".piu-card-choice .who"));
        Assert.Equal("Only want your own scores? Then you don’t need a tool: your Account page has an API token for that.", Text(page, ".mk-form > .quiet"));
        Assert.Equal("/Account?tab=api", page.Find(".mk-form > .quiet a").GetAttribute("href"));
        Assert.Contains("You can add it later. Being listed needs one: DrMurloc reads it before approving, and players see a link to it.", page.Markup);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-008")]
    [Trait("Verifies", "CONSOLE-014")]
    [InlineData("nightjar", true, "Discord: @nightjar. DrMurloc can reach you here if anything goes wrong, for your players or for you.")]
    [InlineData(null, true, "Discord: linked. DrMurloc can reach you here if anything goes wrong, for your players or for you.")]
    [InlineData(null, false, "Discord isn’t linked. Nobody else can connect until it is. You can link it as soon as the tool exists.")]
    public async Task ItSaysHowTheMakersDiscordStands(string? handle, bool isLinked, string words)
    {
        HasLinked(handle, isLinked);

        var page = await AtItsNameAsync();

        Assert.Equal(words, Text(page, ".mk-discord p"));
        Assert.Equal(handle == null ? [] : ["@nightjar"], Texts(page, ".mk-discord b[translate=no]"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task WithoutDiscordASiteIsNotToldThatNobodyCanConnect()
    {
        HasLinked(null, false);
        var page = await AtItsNameAsync();

        await PickAsync(page, "Listing only");
        Assert.Equal("Discord · Not linked", Text(page, ".mk-discord p"));

        await PickAsync(page, "It reads player scores");
        Assert.StartsWith("Discord isn’t linked. Nobody else can connect until it is.", Text(page, ".mk-discord p"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-008")]
    [InlineData("It reads player scores", ToolKind.Integrated, "/api?new")]
    [InlineData("Listing only", ToolKind.ListingOnly, "?new#directory")]
    public async Task CreateRegistersItAndOpensItsFirstLine(string kind, ToolKind sent, string opens)
    {
        var page = await AtItsNameAsync();

        await PickAsync(page, kind);
        await TypeAsync(page, "Name", "  Pad Pal ");
        await TypeAsync(page, "Public source repository", " https://git.example.com/pad-pal ");
        await CreateAsync(page);

        Assert.Equal(new[] { new CreateToolCommand("Pad Pal", "https://git.example.com/pad-pal", sent) }, _sent);
        Assert.Equal($"{Address}{opens}", At);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task CreateWaitsForANameThatFits()
    {
        var page = await AtItsNameAsync();
        bool IsOff() => page.Find(".mk-form > .piu-btn").HasAttribute("disabled");
        Assert.True(IsOff());

        await TypeAsync(page, "Name", "   ");
        Assert.True(IsOff());
        await TypeAsync(page, "Name", new string('a', 65));
        Assert.True(IsOff());
        await TypeAsync(page, "Name", new string('a', 64));
        Assert.False(IsOff());
        await TypeAsync(page, "Public source repository", $"https://git.example.com/{new string('a', 500)}");
        Assert.True(IsOff());
        await CreateAsync(page);
        Assert.Empty(_sent);

        await TypeAsync(page, "Public source repository", "");
        await CreateAsync(page);
        Assert.Equal(new[] { new CreateToolCommand(new string('a', 64)) }, _sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task PressedAgainWhileItIsMadeOrAfterwardsItMakesOneTool()
    {
        var making = new TaskCompletionSource<Guid>();
        _answer = () => making.Task;
        var page = await AtItsNameAsync();
        await TypeAsync(page, "Name", "Pad Pal");

        var first = CreateAsync(page);
        await CreateAsync(page);
        await page.FindAll(".mk-form .piu-box")[0].TriggerEventAsync("onwriting", new WritingEventArgs { ByEnter = true });
        Assert.Equal("true", page.Find(".mk-form > .piu-btn").GetAttribute("aria-busy"));
        making.SetResult(Id);
        await first;
        await CreateAsync(page);

        Assert.Single(_sent);
        Assert.Equal($"{Address}/api?new", At);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task WhoLeavesWhileItIsMadeDoesNotStopItHalfway()
    {
        var making = new TaskCompletionSource<Guid>();
        _answer = () => making.Task;
        var page = await AtItsNameAsync();
        await TypeAsync(page, "Name", "Pad Pal");
        var create = CreateAsync(page);

        DisposeComponents();

        Assert.False(_stops.IsCancellationRequested);
        making.SetResult(Id);
        await create;
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task ASourceThatIsNoLinkIsSaidAtItsBoxAndNothingIsSent()
    {
        var page = await AtItsNameAsync();
        await TypeAsync(page, "Name", "Pad Pal");
        await TypeAsync(page, "Public source repository", "git.example.com/pad-pal");

        await CreateAsync(page);

        Assert.Empty(_sent);
        Assert.Equal("“git.example.com/pad-pal” isn’t a valid link. Include https://", Text(page, ".mk-form .error"));

        await TypeAsync(page, "Public source repository", "https://git.example.com/pad-pal");
        Assert.Empty(page.FindAll(".mk-form .error"));
        await CreateAsync(page);
        Assert.Single(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    public async Task ARefusalIsToldAndWhatWasTypedStays()
    {
        _answer = () => throw new Refused("You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord.");
        var page = await AtItsNameAsync();
        await TypeAsync(page, "Name", "Pad Pal");

        await CreateAsync(page);

        var message = Assert.Single(JSInterop.Messages());
        Assert.Equal(("You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord.", "danger"), (message.Words, message.Tone));
        Assert.Equal("/Developers?new", At);
        Assert.Equal("Pad Pal", page.FindAll(".mk-form .piu-box input")[0].GetAttribute("value"));
        Assert.Null(page.Find(".mk-form > .piu-btn").GetAttribute("aria-busy"));
    }

    private sealed class Refused(string message) : CommunityToolsException(message);
}
