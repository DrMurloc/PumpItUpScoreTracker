using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Razor.Hosting;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DestinationPagesTests
{
    private static readonly Dictionary<string, string[]> LeftOut = new()
    {
        ["an admin page, which the maintainer's own menu leads to and the search file never names"] = new[]
        {
            "/Admin", "/Admin/{Part}", "/Admin/{Part}/{Job}", "/Admin/BulkAddCharts", "/Admin/Comments", "/Admin/CommunityTools",
            "/Admin/OfficialLeaderboards", "/Admin/PiuCenter", "/Admin/Seasons", "/Admin/Site/database", "/Admin/Toggles", "/Admin/Translations"
        },
        ["for whoever builds the site"] = new[]
        {
            "/Components", "/Components/{Name}", "/Dev/Populate", "/Dev/Recap/{Who}"
        },
        ["an invite, or a link that is a secret"] = new[]
        {
            "/Communities/Invite/{InviteCode:guid}", "/CommunityTools/Invite/{Code:guid}", "/Rivals/Invite/{Code}",
            "/Tournament/Join/{Token:guid}", "/Randomizer/Settings/{Token:guid}", "/Randomizer/Live/{Slug:guid}"
        },
        ["one chart, which the search finds as a song"] = new[] { "/Charts/{MixSlug}/{SongSlug}/{DifficultySlug}" },
        ["one song, opened from its charts and from the songs beside the chart list"] = new[] { "/Songs/{song}" },
        ["the songs and the people who made them, tabs beside the chart list"] = new[] { "/Songs", "/Artists", "/StepArtists", "/Mixes" },
        ["one mix or one of its updates, opened from that list, from the bar of mixes and from a song"] = new[] { "/Mixes/{mix}", "/Mixes/{mix}/{version}" },
        ["one of those people, opened from their songs, their charts and the lists beside the chart list"] = new[] { "/Artists/{artist}", "/StepArtists/{artist}" },
        ["one tier list folder, which the search finds as a folder"] = new[]
        {
            "/TierLists/{ChartTypeRoute}/{LevelRoute:int}"
        },
        ["one community's pages, opened from its leaderboard"] = new[] { "/Community/Discord", "/Community/Members" },
        ["one tool's pages, opened from Developers"] = new[]
        {
            "/Developers/{ToolId:guid}", "/Developers/{ToolId:guid}/api", "/Developers/{ToolId:guid}/code",
            "/Developers/{ToolId:guid}/insights", "/Developers/{ToolId:guid}/players",
            "/Developers/{ToolId:guid}/webhooks"
        },
        ["one tournament's pages, or one season's or session's of March of Murlocs"] = new[]
        {
            "/Tournament/{TournamentId:guid}", "/Tournament/{TournamentId:guid}/Match/{Slug:guid}",
            "/Tournament/{TournamentId:guid}/Qualifiers", "/Tournament/{TournamentId:guid}/Qualifiers/Admin",
            "/MarchOfMurlocs/{SeasonId:guid}", "/MarchOfMurlocs/Session/{SessionId:guid}",
            "/MarchOfMurlocs/Session/{SessionId:guid}/Edit", "/MarchOfMurlocs/Record/{BoardId:guid}"
        },
        ["a step of signing in; Login is in the list"] = new[] { "/Welcome", "/PiuGameLogin", "/Setup" },
        ["an old address that only sends you on"] = new[] { "/PhoenixToXXCalculator" },
        ["what an address without a page answers"] = new[] { "/not-found", "/{*NotFoundPath}", "/Error" }
    };

    private static readonly string[] AnsweredByNoPage = { "/swagger", "/Logout", "/Login" };

    private static readonly IReadOnlyList<(string Address, Type Page)> Pages = PagesOfTheSite();

    [Fact]
    public void EveryPageIsADestinationOrLeftOutForAReason()
    {
        var leftOut = LeftOut.Values.SelectMany(pages => pages).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var problems = Pages.Where(p => !IsInTheList(p.Address) && !leftOut.Contains(p.Address))
            .Select(p => $"{p.Address} ({p.Page.Name}) is neither in Destinations nor left out here for a reason")
            .Concat(leftOut.Where(IsInTheList).Select(a => $"{a} is in Destinations: take it off the list here"))
            .Concat(leftOut.Where(a => Pages.All(p => !p.Address.Equals(a, StringComparison.OrdinalIgnoreCase)))
                .Select(a => $"{a} is no page any more: take it off the list here"))
            .ToArray();

        Assert.True(Pages.Count > 80, $"Only {Pages.Count} addresses found: the scan no longer sees the pages.");
        Assert.True(problems.Length == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-001")]
    public void EveryDestinationOnTheSiteOpensAPage()
    {
        var lost = Destinations.All.SelectMany(d => d.AlsoAt.Prepend(d.Address)).Where(a => a.StartsWith('/'))
            .Where(a => !AnsweredByNoPage.Contains(a) && !Pages.Any(p => Opens(a, p.Address)));

        Assert.Empty(lost);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-017")]
    public void WhatAVisitorIsAskedToSignInForIsAPage()
    {
        var visitor = new DestinationViewer(false, false, _ => true);
        var asked = Enum.GetValues<MixEnum>().SelectMany(mix => Destinations.Offered(mix, visitor)).Where(d => d.NeedsAccount);

        Assert.DoesNotContain(asked, d => AnsweredByNoPage.Contains(d.Address));
    }

    [Fact]
    public void ADestinationIsBehindTheToggleItsPageIsBehind()
    {
        var hidden = Pages.Select(p => (p.Address, p.Page.GetCustomAttribute<BehindToggleAttribute>()?.Toggle))
            .Where(p => p.Toggle != null)
            .SelectMany(p => Destinations.All.Where(d => Opens(d.Address, p.Address)),
                (page, destination) => (Destination: destination, page.Toggle))
            .ToArray();

        Assert.NotEmpty(hidden);
        Assert.All(hidden, h => Assert.True(h.Destination.Toggle == h.Toggle, h.Destination.Id));
    }

    private static bool IsInTheList(string page)
    {
        return Destinations.All.SelectMany(d => d.AlsoAt.Prepend(d.Address)).Any(address => Opens(address, page));
    }

    private static bool Opens(string address, string page)
    {
        var own = address.Split('?', '#')[0].Split('/');
        var asked = page.Split('/');
        return own.Length == asked.Length && own.Zip(asked).All(part =>
            !part.Second.StartsWith('{')
                ? part.First.Equals(part.Second, StringComparison.OrdinalIgnoreCase)
                : !part.Second.StartsWith("{*") && (part.First.StartsWith('{') || !part.Second.Contains(':')));
    }

    private static IReadOnlyList<(string Address, Type Page)> PagesOfTheSite()
    {
        var site = typeof(App).Assembly;
        var components = site.GetTypes()
            .SelectMany(t => t.GetCustomAttributes<RouteAttribute>(false).Select(r => (r.Template, t)));
        var razorPages = site.GetCustomAttributes<RazorCompiledItemAttribute>()
            .Where(i => i.Kind == "mvc.1.0.razor-page")
            .Select(i => (i.Type.GetCustomAttributes<RazorCompiledItemMetadataAttribute>()
                .SingleOrDefault(m => m.Key == "RouteTemplate")?.Value ?? AddressOfFile(i.Identifier), i.Type));
        return components.Concat(razorPages).ToArray();
    }

    private static string AddressOfFile(string file)
    {
        return file["/Pages".Length..^".cshtml".Length];
    }
}
