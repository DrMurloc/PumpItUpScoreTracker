using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.Admin.Parts;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelAdminTests : PanelTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 15, 0, 0, TimeSpan.Zero);

    private AdminNews News => Services.GetRequiredService<AdminNews>();

    private async Task<IRenderedComponent<PanelShell>> RenderAsync(bool isMaintainer, bool isSignedIn = true, string address = "/WeeklyCharts")
    {
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(isMaintainer);
        var model = await BuildAsync(isSignedIn: isSignedIn, address: address);
        return RenderComponent<PanelShell>(p => p.Add(shell => shell.Model, model));
    }

    private static string Words(AngleSharp.Dom.IElement element) => string.Join(' ', element.Children.Select(child => child.TextContent.Trim()).Where(words => words.Length > 0));

    private static (string, string?)[] AdminIn(IRenderedFragment shell, string where) => shell.FindAll($"{where} .sh-group").Single(group => group.QuerySelector("h3")!.TextContent == "Admin")
        .QuerySelectorAll("a").Select(entry => (Words(entry), entry.GetAttribute("href"))).ToArray();

    private static RunRecord Crash(string name) => new(Guid.NewGuid(), name, RunKind.Job, Now.AddMinutes(-3), Now.AddMinutes(-2), RunOutcome.Crashed, 1, TimeSpan.FromMinutes(1), [], 0, 0);

    [Fact]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "NAV-030")]
    public async Task TheMaintainersMenuHasEveryPartAsLastGroupOnTheDesktopAndOnAPhone()
    {
        var shell = await RenderAsync(true, address: "/admin/ratings");
        var entries = AdminParts.All.Select(part => (part.Name, (string?)part.Href)).Prepend(("Overview", "/Admin")).ToArray();

        Assert.Equal(11, entries.Length);
        Assert.Equal(entries, AdminIn(shell, "[data-panel=panel]"));
        Assert.Equal(entries, AdminIn(shell, "[data-panel=sheet]"));
        Assert.Equal("Admin", shell.FindAll("[data-panel=sheet] .sh-group > h3").Last().TextContent);
        Assert.Equal(4, shell.Find(".sh-columns").ChildElementCount);
        Assert.Equal("/Admin/Ratings", Assert.Single(shell.FindAll("[data-panel=panel] .sh-menu a[aria-current]")).GetAttribute("href"));
        Assert.Empty(shell.FindAll(".sh-count, .sh-trouble:not([hidden])"));
        Assert.Equal(["Your page", "Import Scores", "Account", "Admin", "Logout"], shell.FindAll("[data-panel=own] a").Select(row => row.TextContent.Replace("PlayerSix", "").Trim()));
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task ACrashPutsADotOnTheAvatarALineInItsMenuAndAMarkBesideThePart()
    {
        News.Hear(Crash("rollup-season-stats"));
        News.Know(AdminParts.Players, 2);
        News.Know(AdminParts.Ratings, 1);

        var shell = await RenderAsync(true);

        Assert.True(Assert.Single(shell.FindAll("[data-panel=face] .sh-trouble")).HasAttribute("data-red"));
        Assert.Equal("Season ratings crashed", shell.Find("[data-panel=own] a[href='/Admin'] small").TextContent);
        Assert.Equal([("Ratings", "!"), ("Players", "2")], shell.FindAll("[data-panel=panel] .sh-count").Select(mark => (mark.ParentElement!.QuerySelector("span")!.TextContent, mark.TextContent)));
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task ThatAToolLosesDataIsAYellowDotAndAYellowMark()
    {
        var days = Enumerable.Range(-13, 14).Select(new DateOnly(2026, 12, 24).AddDays).Select(day => new ToolDayRecord(day, 10, 5, 5, 0, null)).ToArray();
        News.Know([new ToolHealthRecord(Guid.NewGuid(), "Slow Ledger", ToolVisibility.Public, WebhookMode.PiuGameSession, 3, days)], []);

        var shell = await RenderAsync(true);

        Assert.False(Assert.Single(shell.FindAll("[data-panel=face] .sh-trouble")).HasAttribute("data-red"));
        Assert.Equal("Slow Ledger loses about half of what it’s sent", shell.Find("[data-panel=own] a[href='/Admin'] small").TextContent);
        Assert.Equal(("Tools", "yellow"), shell.FindAll("[data-panel=panel] .sh-count").Select(mark => (mark.ParentElement!.QuerySelector("span")!.TextContent, mark.GetAttribute("data-trouble"))).Single());
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task TheMaintainersPartAsksNobodyForAnything()
    {
        await RenderAsync(false);
        var asked = Mediator.Invocations.Count;
        await RenderAsync(true);

        Assert.True(Mediator.Invocations.Count <= 2 * asked);
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0].GetType().Namespace!.StartsWith("ScoreTracker.Operations", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "NAV-030")]
    public async Task NobodyElseGetsAWordOfIt(bool isSignedIn)
    {
        News.Hear(Crash("rollup-season-stats"));
        News.Know(AdminParts.Players, 2);

        var shell = await RenderAsync(false, isSignedIn);

        Assert.DoesNotContain("admin", shell.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Season ratings", shell.Markup);
        Assert.Equal(3, shell.Find(".sh-columns").ChildElementCount);
        Assert.Empty(shell.FindAll(".sh-count, .sh-trouble"));
    }

    [Fact]
    [Trait("Verifies", "NAV-017")]
    public void TheSearchFileNamesNoAdminPage()
    {
        Assert.DoesNotContain(Destinations.All, each => each.AlsoAt.Prepend(each.Address).Any(address => address.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)));
    }
}
