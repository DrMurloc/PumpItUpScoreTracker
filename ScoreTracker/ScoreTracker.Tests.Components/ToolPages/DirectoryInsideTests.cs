using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class DirectoryInsideTests : ToolPageTestBase
{
    private const string Discord = "https://discord.gg/AvS5PxnvSN";
    private const string Write = "Message DrMurloc on Discord";
    private const string PutItInTheQueue = "Put it in your queue";

    private static readonly string Here = $"{Address}#directory";

    private readonly List<IBaseRequest> _sent = new();

    private static MadeUpTool WithNothingSaid() => new MadeUpTool().With(t => t with { Description = null, Url = null, RepositoryUrl = null });

    private IRenderedComponent<ConsoleTool> OpenDirectory(MadeUpTool tool)
    {
        ThereIs(tool);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateToolCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest sent, CancellationToken _) =>
        {
            var wants = (UpdateToolCommand)sent;
            _sent.Add(wants);
            ThereIs(tool.With(t => t with
            {
                Name = wants.Name, Description = wants.Description, Url = AsTheServerKeepsIt(wants.Url), RepositoryUrl = AsTheServerKeepsIt(wants.RepositoryUrl),
                Visibility = t.Visibility == ToolVisibility.Public ? ToolVisibility.PendingApproval : t.Visibility
            }));
        });
        Mediator.Setup(m => m.Send(It.IsAny<RequestToolListingCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest sent, CancellationToken _) =>
        {
            _sent.Add(sent);
            ThereIs(tool.With(t => t with { Visibility = ToolVisibility.PendingApproval, RejectionReason = null }));
        });
        return Open<ConsoleTool>(Here);
    }

    private static string? AsTheServerKeepsIt(string? link) => link == null ? null : new Uri(link).ToString();

    private static IElement Box(IRenderedFragment page, string label)
    {
        var field = page.FindAll(".tp-entry .piu-field").Single(each => each.QuerySelector("label")!.TextContent.Split(" optional")[0].Trim() == label);
        return field.QuerySelector("input, textarea")!;
    }

    private static Task TypeAsync(IRenderedFragment page, string label, string words) => Box(page, label).ChangeAsync(new ChangeEventArgs { Value = words });

    private static string? ErrorAt(IRenderedFragment page, string label) =>
        page.FindAll(".tp-entry .piu-field").Single(each => each.QuerySelector("label")!.TextContent.Split(" optional")[0].Trim() == label).QuerySelector(".error")?.TextContent.Trim();

    private static string[] Steps(IRenderedFragment page) => page.FindAll(".piu-formstep").Select(step => step.GetAttribute("data-state")!).ToArray();

    private static string Bar(IRenderedFragment page) => page.Find(".piu-savebar").GetAttribute("data-state")!;

    private static Task SaveAsync(IRenderedFragment page) => page.Find("[data-save]").ClickAsync(new MouseEventArgs());

    private static IElement Act(IRenderedFragment page, string words) => page.FindAll(".piu-formstep .piu-btn").Single(button => button.TextContent.Trim() == words);

    private static string? Why(IRenderedFragment page) => page.FindAll(".piu-formstep .piu-why > small").SingleOrDefault()?.TextContent;

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    [Trait("Verifies", "CONSOLE-016")]
    public async Task TheStepsCloseWhileItIsTypedAndNothingIsSaved()
    {
        var page = OpenDirectory(WithNothingSaid().WithoutDiscord());
        Assert.Equal(("What the directory shows", "Players read this before they connect."), (Text(page, ".shows .piu-h2"), Text(page, ".shows .piu-head .note")));
        Assert.Equal(new[] { "done", "open", "optional", "open", "open", "open" }, Steps(page));
        Assert.Equal("Still open: a description, a source link and your Discord", Why(page));

        await TypeAsync(page, "Description", "Plans a set night.");
        await TypeAsync(page, "Its site", "https://planner.example");
        await TypeAsync(page, "Public source repository", "https://github.com/example/planner");

        Assert.Equal(new[] { "done", "changed", "changed", "changed", "open", "open" }, Steps(page));
        Assert.Equal("Still open: your Discord", Why(page));
        Assert.Equal(("changed", "3 changes"), (Bar(page), Text(page, ".piu-savebar .words")));

        await TypeAsync(page, "Name", "  ");
        await TypeAsync(page, "Its site", "");
        Assert.Equal(new[] { "open", "changed", "optional", "changed", "open", "open" }, Steps(page));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public async Task TheCopyShowsTheRowAsPlayersWillReadIt()
    {
        var page = OpenDirectory(new MadeUpTool());
        Assert.Equal(("Arrow Almanac by NIGHTJAR", "What to play next", "1,116 players"), (Text(page, ".tp-seen .title"), Text(page, ".tp-seen .ct-text"), Text(page, ".tp-seen .end")));

        await TypeAsync(page, "Name", "Pad Pal ");
        await TypeAsync(page, "Description", "Finds you a pad.");
        Assert.Equal(("Pad Pal by NIGHTJAR", "Finds you a pad."), (Text(page, ".tp-seen .title"), Text(page, ".tp-seen .ct-text")));

        await TypeAsync(page, "Name", "");
        await TypeAsync(page, "Description", "");
        Assert.Equal("… by NIGHTJAR", Text(page, ".tp-seen .title"));
        Assert.Empty(page.FindAll(".tp-seen .ct-text"));
        Assert.Equal("Arrow Almanac", Text(page, "h1"));
        Assert.NotNull(page.Find(".tp-seen > [inert]"));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("tracker.example.com")]
    [InlineData("ftp://tracker.example.com")]
    public async Task OnlyAWebAddressBecomesALinkInTheCopy(string typed)
    {
        var page = OpenDirectory(new MadeUpTool().OnlyASite());
        Assert.Contains("https://padfinder.example", page.FindAll(".tp-seen a").Select(link => link.GetAttribute("href")));

        await TypeAsync(page, "Link", typed);
        await TypeAsync(page, "Public source repository", typed);

        Assert.DoesNotContain(page.FindAll(".tp-seen a"), link => link.GetAttribute("href") != null);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public async Task SaveSendsEveryFieldTrimmedInOneCommandAndTheBarGoes()
    {
        var page = OpenDirectory(new MadeUpTool());
        Assert.Equal(("none", "Save"), (Bar(page), page.Find("[data-save]").TextContent.Trim()));

        await TypeAsync(page, "Name", " Pad Pal ");
        await TypeAsync(page, "Description", "  ");
        await TypeAsync(page, "Its site", " https://padpal.example ");
        await SaveAsync(page);

        Assert.Equal(new[] { new UpdateToolCommand(Id, "Pad Pal", null, "https://padpal.example", "https://github.com/example/almanac") }, _sent);
        Assert.Equal(("saved", "0"), (Bar(page), page.Find(".piu-savebar").GetAttribute("data-n")));
        Assert.Equal(("Pad Pal", "https://padpal.example/"), (Text(page, "h1"), Box(page, "Its site").GetAttribute("value")));
        Assert.Equal(new[] { "done", "open", "done", "done", "done", "open" }, Steps(page));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    [Trait("Verifies", "REVIEW-007")]
    public async Task SavingAListedToolSaysThatItGoesBackToReview()
    {
        var page = OpenDirectory(new MadeUpTool().Listed(clicks: 214));
        Assert.Equal("Players read this before they connect. Change any of it, and it leaves the directory until DrMurloc has approved it again.", Text(page, ".shows .piu-head .note"));
        Assert.Equal(new[] { "done", "done", "done", "done", "done", "done" }, Steps(page));

        await TypeAsync(page, "Description", "Something else.");
        Assert.Equal("Save, and back to review", page.Find("[data-save]").TextContent.Trim());
        await SaveAsync(page);

        Assert.Equal(("Awaiting review", "waiting"), (Text(page, ".tp-chips .piu-tag"), Steps(page)[^1]));
        Assert.Equal("Players read this before they connect.", Text(page, ".shows .piu-head .note"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public async Task WhatWasPutBackIsNoChangeAndNothingIsSaved()
    {
        var page = OpenDirectory(new MadeUpTool().Listed());

        await TypeAsync(page, "Description", "Something else.");
        await TypeAsync(page, "Description", "What to play next ");
        Assert.Equal("none", Bar(page));

        await TypeAsync(page, "Name", "");
        await TypeAsync(page, "Its site", "nothing");
        await SaveAsync(page);
        await page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

        Assert.Equal(("none", "Arrow Almanac", "https://almanac.example"), (Bar(page), Box(page, "Name").GetAttribute("value"), Box(page, "Its site").GetAttribute("value")));
        Assert.Null(ErrorAt(page, "Name"));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public async Task ABareHostAndABlankNameAreRefusedAtTheirBoxesUntilTheyChange()
    {
        var page = OpenDirectory(new MadeUpTool());
        await TypeAsync(page, "Name", " ");
        await TypeAsync(page, "Its site", "tracker.example.com");
        await TypeAsync(page, "Public source repository", "javascript:alert(1)");
        Assert.Equal(new string?[] { null, null, null }, new[] { ErrorAt(page, "Name"), ErrorAt(page, "Its site"), ErrorAt(page, "Public source repository") });

        await SaveAsync(page);

        Assert.Equal(new[] { "Name was empty.", "“tracker.example.com” isn’t a valid link. Include https://", "“javascript:alert(1)” isn’t a valid link. Include https://" },
            new[] { ErrorAt(page, "Name"), ErrorAt(page, "Its site"), ErrorAt(page, "Public source repository") });
        Assert.Equal(("problems", "3 things to fix"), (Bar(page), Text(page, ".piu-savebar .words")));
        Assert.Empty(_sent);

        await TypeAsync(page, "Name", "Pad Pal");
        await TypeAsync(page, "Its site", "https://tracker.example.com");
        await TypeAsync(page, "Public source repository", "http://git.example/padpal");
        Assert.Equal("changed", Bar(page));
        await SaveAsync(page);

        Assert.Equal(new[] { new UpdateToolCommand(Id, "Pad Pal", "What to play next", "https://tracker.example.com", "http://git.example/padpal") }, _sent);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-012")]
    [InlineData(true, "That tool is somebody else’s.")]
    [InlineData(false, "That didn’t save. Your changes are still here.")]
    public async Task ASaveThatDoesNotGetThroughKeepsWhatWasTyped(bool isRefused, string says)
    {
        var page = OpenDirectory(new MadeUpTool());
        Mediator.Setup(m => m.Send(It.IsAny<UpdateToolCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(isRefused ? new Refused(says) : new InvalidOperationException("No server"));
        await TypeAsync(page, "Name", "Pad Pal");

        await SaveAsync(page);

        Assert.Equal(("failed", says, "Pad Pal", "Arrow Almanac"), (Bar(page), Text(page, ".piu-savebar .words"), Box(page, "Name").GetAttribute("value"), Text(page, "h1")));
        Assert.DoesNotContain("No server", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));

        await page.Find("[data-undo]").ClickAsync(new MouseEventArgs());
        await TypeAsync(page, "Name", "Pad Pal");
        Assert.Equal("changed", Bar(page));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public async Task WhatIsTypedWhileItSavesIsStillAChange()
    {
        var tool = new MadeUpTool();
        var page = OpenDirectory(tool);
        var saving = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<UpdateToolCommand>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await saving.Task;
            ThereIs(tool.With(t => t with { Name = "Pad Pal", Description = "The maintainer was here." }));
        });
        await TypeAsync(page, "Name", "Pad Pal");

        var saves = SaveAsync(page);
        await TypeAsync(page, "Name", "Pad Pal 2");
        saving.SetResult();
        await saves;

        Assert.Equal(("changed", "1 change", "Pad Pal 2"), (Bar(page), Text(page, ".piu-savebar .words"), Box(page, "Name").GetAttribute("value")));
        Assert.Equal("The maintainer was here.", Box(page, "Description").GetAttribute("value"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-016")]
    [InlineData(ToolVisibility.Private)]
    [InlineData(ToolVisibility.Rejected)]
    public async Task OnePressOpensDiscordAndPutsTheToolInTheQueue(ToolVisibility visibility)
    {
        var page = OpenDirectory(new MadeUpTool().With(t => t with { Visibility = visibility, RejectionReason = visibility == ToolVisibility.Rejected ? "The repository is empty." : null }));
        var button = Act(page, Write);
        Assert.Equal((Discord, "_blank", "noopener", "primary", null), (button.GetAttribute("href"), button.GetAttribute("target"), button.GetAttribute("rel"), button.GetAttribute("data-kind"), Why(page)));
        Assert.Equal("DrMurloc looks at every tool before it’s listed. This opens Discord and puts yours in the review queue.", Texts(page, ".tp-fact > p")[^1]);

        page.HasWhatItsScriptLooksFor(".tp-asks > a[target=_blank]");

        await button.ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { new RequestToolListingCommand(Id) }, _sent);
        Assert.Equal("It’s in the review queue", Assert.Single(JSInterop.Messages()).Words);
        Assert.Equal(("Awaiting review", "waiting"), (Text(page, ".tp-chips .piu-tag"), Steps(page)[^1]));
        Assert.Equal("Waiting on a human — give them a nudge", Text(page, ".tp-fact b:not([translate])"));
        Assert.Empty(page.FindAll(".tp-turned"));

        var again = Act(page, Write);
        Assert.Equal((Discord, "_blank"), (again.GetAttribute("href"), again.GetAttribute("target")));
        await Assert.ThrowsAsync<MissingEventHandlerException>(() => again.ClickAsync(new MouseEventArgs()));
        Assert.Single(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    public async Task TheButtonIsOffWhileSomethingIsMissingAndWhileSomethingIsNotSaved()
    {
        var page = OpenDirectory(WithNothingSaid());
        Assert.Equal((null, "true", "Still open: a description and a source link"), (Act(page, Write).GetAttribute("href"), Act(page, Write).GetAttribute("aria-disabled"), Why(page)));
        await Act(page, Write).ClickAsync(new MouseEventArgs());

        await TypeAsync(page, "Description", "Plans a set night.");
        await TypeAsync(page, "Public source repository", "https://github.com/example/planner");
        Assert.Equal((null, "true", "Save first.", "secondary"), (Act(page, Write).GetAttribute("href"), Act(page, Write).GetAttribute("aria-disabled"), Why(page), Act(page, Write).GetAttribute("data-kind")));
        await Act(page, Write).ClickAsync(new MouseEventArgs());
        Assert.Empty(_sent);

        await SaveAsync(page);

        Assert.Equal((Discord, null), (Act(page, Write).GetAttribute("href"), Why(page)));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    public async Task AToolThatIsOnlyASiteNeedsItsLinkToo()
    {
        var page = OpenDirectory(new MadeUpTool().OnlyASite().With(t => t with { Url = null }));

        Assert.Equal("Players read this before they visit.", Text(page, ".shows .piu-head .note"));
        Assert.Equal(new[] { "done", "done", "open", "done", "done", "open" }, Steps(page));
        Assert.Equal("Still open: a link", Why(page));
        await TypeAsync(page, "Link", "https://padfinder.example");
        Assert.Equal("Save first.", Why(page));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    public async Task ARequestThatIsRefusedSaysWhyAndTheButtonIsBack()
    {
        var page = OpenDirectory(new MadeUpTool());
        Mediator.Setup(m => m.Send(It.IsAny<RequestToolListingCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new Refused("Link your Discord first."));

        await Act(page, Write).ClickAsync(new MouseEventArgs());

        Assert.Equal(("Link your Discord first.", "danger"), (JSInterop.Messages().Single().Words, JSInterop.Messages().Single().Tone));
        Assert.Equal(("Not listed", null), (Text(page, ".tp-chips .piu-tag"), Act(page, Write).GetAttribute("aria-busy")));
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    [Trait("Verifies", "REVIEW-010")]
    public async Task TheMaintainerPutsSomebodyElsesToolInTheirQueueAndNothingOpens()
    {
        SignedInAs(Owner.Id, "Owner");
        var page = OpenDirectory(new MadeUpTool().TurnedDown());
        Assert.Equal("DrMurloc looks at every tool before it’s listed.", Texts(page, ".tp-fact > p")[^1]);
        Assert.Equal("BUTTON", Act(page, PutItInTheQueue).TagName);
        await TypeAsync(page, "Description", "");
        Assert.Equal("Still open: a description", Why(page));
        await TypeAsync(page, "Description", "What to play next");

        await Act(page, PutItInTheQueue).ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { new RequestToolListingCommand(Id) }, _sent);
        Assert.Equal("It’s in your queue", Text(page, ".tp-fact b:not([translate])"));
        Assert.Equal("/Admin/CommunityTools", page.Find(".tp-fact .quiet a").GetAttribute("href"));
        Assert.DoesNotContain(Discord, page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    public void AToolThatWasTurnedDownSaysWhyAboveItsSteps()
    {
        var page = OpenDirectory(new MadeUpTool().TurnedDown("The repository is empty. Push the code and ask again."));

        Assert.Equal(("The listing was turned down", "The repository is empty. Push the code and ask again."), (Text(page, ".tp-turned b"), Text(page, ".tp-turned p")));
        Assert.True(page.Markup.IndexOf("tp-turned\"", StringComparison.Ordinal) < page.Markup.IndexOf("piu-formsteps", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-016")]
    [InlineData(false, 214, "Players have pressed its source code 214 times, counting every time it was listed.")]
    [InlineData(false, 1, "Players have pressed its source code 1 time, counting every time it was listed.")]
    [InlineData(true, 1214, "Players have pressed Visit or its source code 1,214 times, counting every time it was listed.")]
    [InlineData(true, 1, "Players have pressed Visit or its source code 1 time, counting every time it was listed.")]
    public void AListedToolSaysSinceWhenAndHowOftenItWasPressed(bool isOnlyASite, int clicks, string says)
    {
        var tool = isOnlyASite ? new MadeUpTool().OnlyASite() : new MadeUpTool();

        var page = OpenDirectory(tool.Listed(clicks));

        Assert.Equal("Listed since {0}.", page.Find(".tp-fact time").GetAttribute("data-prefix"));
        Assert.Equal((2026, says), (DateTimeOffset.Parse(page.Find(".tp-fact time").GetAttribute("datetime")!).Year, Texts(page, ".tp-fact .quiet")[^1]));
        Assert.DoesNotContain(Write, page.Markup);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-013")]
    [Trait("Verifies", "CONSOLE-014")]
    [InlineData("nightjar", "@nightjar")]
    [InlineData(null, "View on Discord (opens a new tab)")]
    public void TheDiscordStepShowsTheMakerHowTheyAreReached(string? handle, string says)
    {
        var page = OpenDirectory(new MadeUpTool().With(t => t with { MakerDiscordHandle = handle }));

        Assert.Equal(says, Text(page, ".piu-formstep:nth-child(5) .tp-fact > p"));
        Assert.Equal("DrMurloc can reach you here if anything goes wrong, for your players or for you. To use a different account, change it on your Account page.", Text(page, ".piu-formstep:nth-child(5) .quiet"));
        Assert.Equal("/Account?tab=signin", page.Find(".piu-formstep:nth-child(5) .quiet a").GetAttribute("href"));
        Assert.Equal(handle == null ? "https://discord.com/users/123456789012345678" : null, page.FindAll(".piu-formstep:nth-child(5) .tp-fact > p:not(.quiet) a").SingleOrDefault()?.GetAttribute("href"));
        Assert.Empty(page.FindAll("[data-discord]"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-013")]
    public void AMakerWithoutDiscordComesBackToTheDirectoryLine()
    {
        var page = OpenDirectory(new MadeUpTool().WithoutDiscord());

        Assert.StartsWith("Link your Discord to let other players share their scores with this tool.", Text(page, ".piu-formstep:nth-child(5) .tp-fact > p"));
        Assert.Equal("Discord asks you to confirm, then brings you back here.", Text(page, ".piu-formstep:nth-child(5) .quiet"));
        Assert.Equal($"/Login/Discord/Link?returnUrl={Uri.EscapeDataString(Here)}", page.Find(".piu-formstep [data-discord]").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-013")]
    public void AToolThatIsOnlyASiteIsNotToldOfPlayersWhoShareWithIt()
    {
        var page = OpenDirectory(new MadeUpTool().OnlyASite().WithoutDiscord());

        Assert.Equal(["Not linked", "Discord asks you to confirm, then brings you back here."], Texts(page, ".piu-formstep:nth-child(5) .tp-fact > p"));
        Assert.Single(page.FindAll(".piu-formstep [data-discord]"));
        Assert.Equal("Still open: your Discord", Why(page));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-013")]
    [InlineData(null, null, false, "Discord Not linked")]
    [InlineData("123", "nightjar", true, "Discord @nightjar")]
    [InlineData(null, null, true, "Discord Not needed for this tool")]
    public void TheMaintainerSeesTheAccountAndNoWayToLinkIt(string? id, string? handle, bool takesPlayers, string says)
    {
        SignedInAs(Owner.Id, "Owner");

        var page = OpenDirectory(new MadeUpTool().With(t => t with { MakerDiscordId = id, MakerDiscordHandle = handle, CanTakePlayers = takesPlayers }));

        Assert.Equal(says, Text(page, ".piu-formstep:nth-child(5) .tp-fact"));
        Assert.Empty(page.FindAll("[data-discord]"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-017")]
    public async Task ADeletedToolIsLeftWithoutAWordAboutWhatWasNotSaved()
    {
        var page = OpenDirectory(new MadeUpTool());
        await TypeAsync(page, "Name", "Pad Pal");

        await page.FindAll("dialog button").Single(button => button.TextContent.Trim() == "Delete tool").ClickAsync(new MouseEventArgs());

        Assert.Equal("/Developers", At);
        Assert.Empty(page.FindAll(".piu-savebar"));
    }

    private sealed class Refused(string message) : CommunityToolsException(message);
}
