using System;
using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelShellTests : PanelTestBase
{
    private async Task<IRenderedComponent<PanelShell>> RenderAsync(MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true, string address = "/About")
    {
        GivenCommunities(("Example Crew", 12), ("Chile", 140));
        var model = await BuildAsync(mix, isSignedIn, address, tournaments: Tournament("Friday Bracket"));
        return RenderComponent<PanelShell>(p => p.Add(shell => shell.Model, model));
    }

    private static string Words(IElement element)
    {
        return string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.Phoenix2, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.Rise, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.RiseArcade, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.XX, true, "Home /", "Tiers /TierLists", "Charts /Charts")]
    [InlineData(MixEnum.Prime2, true, "Home /", "Tiers /TierLists", "Charts /Charts")]
    [InlineData(MixEnum.Phoenix, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Phoenix2, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Rise, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.RiseArcade, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.XX, false, "Tiers /TierLists", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Prime2, false, "Tiers /TierLists", "Charts /Charts", "Sign in /Login")]
    [Trait("Verifies", "NAV-028")]
    [Trait("Verifies", "NAV-004")]
    public async Task TheSlotsAreYoursAndTheMixsAndMenuIsLast(MixEnum mix, bool isSignedIn, params string[] slots)
    {
        var shell = await RenderAsync(mix, isSignedIn);
        var all = shell.Find("[data-panel=slots]").Children;

        Assert.Equal(slots, all.SkipLast(1).Select(slot => $"{Words(slot)} {slot.GetAttribute("href")}"));
        Assert.Equal(("Menu", "BUTTON", shell.Find("[data-panel=sheet]").Id), (Words(all.Last()), all.Last().TagName, all.Last().GetAttribute("popovertarget")));
        Assert.All(all, slot => Assert.NotEmpty(slot.QuerySelector("svg")!.Children));
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/weeklycharts", "Weekly")]
    [InlineData("/WeeklyCharts/", "Weekly")]
    [InlineData("/TierLists/Double/22", "Tiers")]
    [InlineData("/Pumbility/Breakdown", "PUMBILITY")]
    [InlineData("/PumbilityCalculator", null)]
    [InlineData("/Titles", null)]
    [Trait("Verifies", "NAV-012")]
    public async Task ThePagesOwnSlotIsMarkedAndTheOnesUnderIt(string address, string? marked)
    {
        var slots = (await RenderAsync(address: address)).FindAll("[data-panel=slot][aria-current=page]");

        Assert.Equal(marked == null ? Array.Empty<string>() : new[] { marked }, slots.Select(Words));
    }

    [Fact]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "NAV-023")]
    public async Task TheSheetIsTheSearchThenEveryPageOfTheMenuInItsOwnOrder()
    {
        var shell = await RenderAsync();
        var sheet = shell.Find("[data-panel=sheet]");

        Assert.Equal(new[] { "Back", "box" }, sheet.FirstElementChild!.Children.Select(c => c.GetAttribute("aria-label") ?? c.GetAttribute("data-panel")));
        Assert.Equal(new[] { "answers", "pages" }, sheet.QuerySelector("[data-panel=scroll]")!.Children.Select(c => c.GetAttribute("data-panel")));
        Assert.Equal(new[] { "My Progress", "Songs & Charts", "Compete", "Leaderboards", "Calculators", "Community" },
            sheet.QuerySelectorAll("[data-panel=pages] h3").Select(Words));
        Assert.Equal(new[] { "Weekly Charts", "Communities", "Chile", "Example Crew", "March of Murlocs", "Rivals", "Friday Bracket" },
            sheet.QuerySelectorAll("[data-panel=pages] > section:nth-child(3) a").Select(Words));
        Assert.Equal(new[] { "community-tools", "discord", "about" },
            sheet.QuerySelectorAll("[data-panel=pages] > section:last-child a").Select(a => a.GetAttribute("data-entry")));

        string[] Pages(string panel) => shell.FindAll($"[data-panel={panel}] [data-entry]").Select(a => $"{Words(a)} {a.GetAttribute("href")}").Order().ToArray();
        Assert.Equal(Pages("panel"), Pages("sheet"));
        Assert.All(sheet.QuerySelectorAll("[data-entry]"), a => Assert.Equal("svg", a.FirstElementChild!.LocalName));
        Assert.Empty(shell.FindAll("[data-panel=panel] [data-entry] > svg:first-child"));
    }

    [Fact]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "NAV-023")]
    public async Task AVisitorsSheetSaysWhatSigningInIsFor()
    {
        var sheet = (await RenderAsync(isSignedIn: false)).Find("[data-panel=sheet]");

        var signIn = sheet.QuerySelector("[data-entry=login]")!;
        Assert.Equal(("Sign inFor PUMBILITY, sessions and imports", "/Login"), (Words(signIn), signIn.GetAttribute("href")));
        Assert.Null(signIn.QuerySelector("svg"));
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "SEARCH-013")]
    public async Task TheShellHasOneOfEachIdAndNothingOfTheOldOne()
    {
        var shell = await RenderAsync();

        var ids = shell.FindAll("[id]").Select(element => element.Id).ToArray();
        Assert.Equal(ids.Distinct(), ids);
        Assert.All(shell.FindAll("input"), box => Assert.Contains(box.GetAttribute("aria-controls"), ids));
        Assert.Equal(2, shell.FindAll("input").Count);
        Assert.Equal(shell.FindAll("template").Select(row => row.GetAttribute("data-empty")).Distinct().Count(), shell.FindAll("template").Count);
        Assert.Empty(shell.FindAll(".shell-appbar, .bottom-nav, [data-more-sheet], [data-search-sheet]"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task WhatIsTypedAndFoundAndYourOwnCommunitiesAreMaskedFromTheAnalyticsOnAPhoneToo()
    {
        var shell = await RenderAsync(address: "/Community/Leaderboard?CommunityName=Chile");
        var sheet = shell.Find("[data-panel=sheet]");

        Assert.Equal("true", sheet.QuerySelector("input")!.GetAttribute("data-clarity-mask"));
        Assert.Equal("true", sheet.QuerySelector("[data-panel=answers]")!.GetAttribute("data-clarity-mask"));
        var naming = shell.FindAll("*").Where(element => element.Closest("[data-panel=mixes]") == null)
            .Where(element => element.ChildNodes.OfType<IText>().Any(text => text.Data.Contains("Chile")) ||
                              element.Attributes.Any(attribute => attribute.Value.Contains("Chile"))).ToArray();
        Assert.Contains(naming, element => sheet.Contains(element));
        Assert.All(naming, element => Assert.NotNull(element.Closest("[data-clarity-mask=true]")));
    }
}
