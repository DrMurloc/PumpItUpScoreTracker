using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelBarTests : PanelTestBase
{
    private async Task<IRenderedComponent<PanelBar>> RenderAsync(MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true,
        string address = "/About")
    {
        var model = await BuildAsync(mix, isSignedIn, address, tournaments: Tournament("Elsewhere Open", link: "https://example.test/open"));
        return RenderComponent<PanelBar>(p => p.Add(bar => bar.Model, model));
    }

    private static string Words(IElement element)
    {
        return string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "SEARCH-013")]
    public async Task TheBarIsMenuTheNameTheSearchWithTheMixInItAndYou()
    {
        var bar = await RenderAsync();

        Assert.Equal(new[] { "menu", null, null, "face", "own", null }, bar.Find("header").Children.Select(c => c.GetAttribute("data-panel")));
        Assert.Equal(("PIU SCORES", "/"), (Words(bar.Find(".sh-wordmark")), bar.Find(".sh-wordmark").GetAttribute("href")));
        var box = bar.Find("[data-panel=box]");
        Assert.Equal("mix", box.FirstElementChild!.GetAttribute("data-panel"));
        Assert.Equal("Find a page, chart or player", box.QuerySelector("input")!.GetAttribute("placeholder"));
        Assert.Equal("Ctrl K", Words(box.QuerySelector("kbd")!));
        Assert.True(box.QuerySelector("[data-panel=empty]")!.HasAttribute("hidden"));
    }

    [Fact]
    [Trait("Verifies", "NAV-009")]
    public async Task YourFaceOpensYourPageImportAccountAndLogout()
    {
        var rows = (await RenderAsync()).FindAll("[data-panel=own] > a");

        Assert.Equal(new[]
        {
            ("PlayerSix Your page", $"/Player/{PlayerSix.Id}"), ("Import Scores", "/UploadPhoenixScores"), ("Account", "/Account"),
            ("Logout", "/Logout")
        }, rows.Select(row => (Words(row).Replace("PlayerSixYour", "PlayerSix Your"), row.GetAttribute("href"))));
        Assert.Equal("https://piu.test/six.png", rows[0].QuerySelector("img")!.GetAttribute("src"));
    }

    [Fact]
    [Trait("Verifies", "NAV-009")]
    public async Task AVisitorSignsInThereInWords()
    {
        var bar = await RenderAsync(isSignedIn: false);

        Assert.Equal(("Sign in", "/Login"), (Words(bar.Find("header > a.piu-btn")), bar.Find("header > a.piu-btn").GetAttribute("href")));
        Assert.Empty(bar.FindAll("[data-panel=own]"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "/img/mixes/phoenix2.png", null, "Phoenix 2")]
    [InlineData(MixEnum.Rise, "/img/mixes/rise.png", null, "Rise")]
    [InlineData(MixEnum.RiseArcade, "/img/mixes/rise.png", "Arcade", "Rise Arcade")]
    [InlineData(MixEnum.FiestaEx, null, null, "Fiesta EX")]
    [Trait("Verifies", "CURMIX-001")]
    public async Task TheMixIsItsLogoAndANameForAPhoneAndAScreenReaderHearsItWhole(MixEnum mix, string? logo, string? besideTheLogo, string name)
    {
        var pill = (await RenderAsync(mix)).Find("[data-panel=mix]");

        Assert.Equal((logo, besideTheLogo, $"Mix: {name}"),
            (pill.QuerySelector("img")?.GetAttribute("src"), pill.QuerySelector(".sh-beside-logo")?.TextContent, pill.GetAttribute("aria-label")));
        Assert.Equal(name, logo == null ? Words(pill) : Words(pill.QuerySelector(".sh-mix-name")!));
    }

    [Fact]
    [Trait("Verifies", "CURMIX-002")]
    public async Task TheMixesAreTodaysInTodaysOrderAndTheOlderOnesHaveNoLogo()
    {
        var mixes = (await RenderAsync(address: "/Charts?Song=love")).Find("[data-panel=mixes] > .in");

        Assert.Equal(new[] { "Phoenix 2", "Rise", "Rise Arcade", "Phoenix", "XX" }, mixes.QuerySelectorAll(":scope > a").Select(Words));
        Assert.Equal("Phoenix 2", Words(Assert.Single(mixes.QuerySelectorAll("[aria-current]"))));
        Assert.Equal("/Mix/Set?mix=Phoenix&redirectUrl=%2fCharts%3fSong%3dlove", mixes.QuerySelectorAll(":scope > a")[3].GetAttribute("href"));
        Assert.Equal("More Mixes", Words(mixes.QuerySelector(":scope > details > summary")!));
        Assert.Equal(MixChoices.Collections.Select(collection => collection.Label), mixes.QuerySelectorAll("details details > summary").Select(Words));
        Assert.Equal(Enum.GetValues<MixEnum>().Length, mixes.QuerySelectorAll("a").Length);
        Assert.Empty(mixes.QuerySelectorAll("details img"));
    }

    [Fact]
    [Trait("Verifies", "NAV-010")]
    public async Task OnlyDiscordAndATournamentsOwnLinkOpenANewTab()
    {
        var entries = (await RenderAsync()).FindAll("[data-panel=pages] a");

        Assert.Equal(new[] { "Elsewhere Open", "Discord" }, entries.Where(a => a.GetAttribute("target") == "_blank")
            .Select(a => Words(a).Replace(" (opens a new tab)", "")));
        Assert.All(entries.Where(a => a.GetAttribute("target") == "_blank"), a =>
        {
            Assert.Equal("noopener", a.GetAttribute("rel"));
            Assert.Contains("(opens a new tab)", a.TextContent);
            Assert.Contains(a.FirstElementChild!.TextContent, new[] { "Elsewhere Open", "Discord" });
        });
    }

    [Fact]
    [Trait("Verifies", "NAV-023")]
    public async Task TheGroupsStandInThreeColumnsAboveTheStrip()
    {
        var menu = (await RenderAsync()).Find("[data-panel=pages]");

        Assert.Equal(new[] { "Songs & Charts, Calculators", "My Progress, Compete", "Leaderboards" },
            menu.QuerySelectorAll(".sh-columns > div").Select(column => string.Join(", ", column.QuerySelectorAll("h3").Select(Words))));
        Assert.Equal(new[] { "PIU Scores", "Official" }, menu.QuerySelectorAll("h4").Select(Words));
        Assert.Equal(new[] { "Overview", "Rankings", "Weekly & Daily", "By the Numbers", "This Week", "Rankings", "Players", "What It Takes" },
            menu.QuerySelectorAll(".sh-columns > div:last-child a").Select(Words));
        Assert.Equal(new[] { "/CommunityTools", "https://discord.gg/MEYvr3bFte", "/About" },
            menu.QuerySelectorAll(".sh-strip > a").Select(a => a.GetAttribute("href")));
        Assert.Equal("about", Assert.Single(menu.QuerySelectorAll("[aria-current=page]")).GetAttribute("data-entry"));
    }

    [Fact]
    [Trait("Verifies", "NAV-023")]
    public async Task APartWithoutAnEntryIsNotShown()
    {
        var menu = (await RenderAsync(MixEnum.Rise)).Find("[data-panel=pages]");

        Assert.Equal(new[] { "PIU Scores" }, menu.QuerySelectorAll("h4").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-014")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorsStartLeadsToThePageAndTheOneThatNeedsAnAccountThroughSigningIn()
    {
        var rows = (await RenderAsync(isSignedIn: false)).FindAll("[data-panel=start] [role=option]");

        Assert.Equal(new[] { "/TierLists", "/WeeklyCharts", "/Charts", "/OfficialLeaderboards/Rankings", "/PumbilityCalculator", "/Login?returnUrl=%2FUploadPhoenixScores" },
            rows.Select(row => row.QuerySelector("a")!.GetAttribute("href")));
        Assert.Equal(new[] { "Songs & Charts", "Compete", "Songs & Charts", "Official", "Calculators", "Sign in" },
            rows.Select(row => Words(row.QuerySelector(".sh-where")!)));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Phoenix2/hdb{0}.png", "Phoenix2/d{0}.png")]
    [InlineData(MixEnum.Phoenix, null, "Phoenix/d{0}.png")]
    [InlineData(MixEnum.XX, null, "difficulty/d{0}.png")]
    public void ADifficultysPictureIsTheOneTheSiteUsesOnThatMixAndNoneWhereItHasNone(MixEnum mix, string? halfDouble, string doubles)
    {
        var template = RenderComponent<PanelEmptyRows>(p => p.Add(rows => rows.Mix, mix)).Find("template[data-empty=ball]");
        var pictures = JsonSerializer.Deserialize<Dictionary<string, string>>(template.GetAttribute("data-pictures")!)!;

        Assert.EndsWith(doubles, pictures["d"]);
        Assert.EndsWith(doubles, pictures["folder-d"]);
        if (halfDouble == null) Assert.DoesNotContain("hd", pictures.Keys);
        else Assert.EndsWith(halfDouble, pictures["hd"]);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task WhatIsTypedAndWhatIsFoundAreMaskedFromTheAnalytics()
    {
        var bar = await RenderAsync();

        Assert.Equal("true", bar.Find("[data-panel=box] input").GetAttribute("data-clarity-mask"));
        Assert.Equal("true", bar.Find("[data-panel=answers]").GetAttribute("data-clarity-mask"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task YourOwnCommunitiesAreMaskedFromTheAnalyticsWhereverTheyStand()
    {
        GivenCommunities(("Example Crew", 12));

        var naming = (await RenderAsync(address: "/Community/Leaderboard?CommunityName=Example%20Crew")).FindAll("*").Where(element =>
            element.ChildNodes.OfType<IText>().Any(text => text.Data.Contains("Example Crew")) ||
            element.Attributes.Any(attribute => attribute.Value.Contains("Example Crew") || attribute.Value.Contains("Example%20Crew"))).ToArray();

        Assert.True(naming.Length > 1);
        Assert.Contains(naming, element => element.GetAttribute("data-here") == "community:Example Crew");
        Assert.All(naming, element => Assert.NotNull(element.Closest("[data-clarity-mask=true]")));
    }
}
