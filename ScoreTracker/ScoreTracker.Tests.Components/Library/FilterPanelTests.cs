using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FilterPanelTests : ComponentTestBase
{
    public FilterPanelTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public void EachChoiceSaysHowManyItWouldLeaveAndTheButtonHowManyThereAre()
    {
        var types = new Choice<string>[] { new("s", "Singles") { Count = 9 }, new("d", "Doubles") { Count = 1204 }, new("c", "Co-op") { Count = 0 } };
        var panel = RenderComponent<FilterPanel>(p => p.Add(f => f.CountWords, "Show 12 charts").Add<ChoiceChips<string>>(f => f.Fields, c => c.Add(x => x.Label, "Type").Add(x => x.Items, types)));

        Assert.Equal(["Singles9", "Doubles1,204", "Co-op0"], panel.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
        Assert.Equal([false, false, true], panel.FindAll(".piu-chip").Select(chip => chip.HasAttribute("data-zero")));
        Assert.Equal(("Show 12 charts", "close"), (panel.Find(".foot > [data-kind=primary]").TextContent, panel.Find(".foot > [data-kind=primary]").GetAttribute("command")));
    }

    [Fact]
    public void TheRarerOnesAreFoldedAndTheirFoldHasTheNameItIsKeptUnder()
    {
        var panel = RenderComponent<FilterPanel>(p => p.Add(f => f.CountWords, "Show 12 charts").Add(f => f.RememberAs, "Charts__MoreFilters")
            .Add<FilterGroup>(f => f.Fields, g => g.Add(x => x.Title, "Your scores").AddChildContent("<i>Passed</i>")).Add(f => f.MoreFields, "<i>Step artist</i>"));
        var more = panel.Find("details.piu-filtermore");

        Assert.Equal(("Charts__MoreFilters", false), (more.GetAttribute("data-remember"), more.HasAttribute("open")));
        Assert.Equal(("More filters", "Step artist"), (more.QuerySelector("summary > span")!.TextContent, more.QuerySelector("summary + .piu-filtergroup")!.TextContent));
        Assert.Equal("Your scores", panel.Find(".body > .piu-filtergroup > .piu-filtergroup > h3.piu-eyebrow").TextContent);

        panel.SetParametersAndRender(p => p.Add(f => f.MoreFields, (RenderFragment?)null));
        Assert.Empty(panel.FindAll("details"));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task ClearAllIsOffWhileNothingIsOn(int filters, bool isOff)
    {
        var cleared = 0;
        var bar = RenderComponent<ListBar>(p => p.Add(b => b.CountWords, "84 charts").Add(b => b.Filters, Enumerable.Range(0, filters).Select(at => new AppliedFilter($"Filter {at}")).ToArray())
            .AddChildContent<FilterPanel>(f => f.Add(x => x.CountWords, "Show 84 charts").Add(x => x.OnClear, () => { cleared++; })));
        var clear = bar.Find("dialog > .foot > [data-unfilter-all]");

        Assert.Equal(("Clear all", isOff), (clear.TextContent, clear.HasAttribute("disabled")));
        if (!isOff) await clear.ClickAsync(new MouseEventArgs());
        Assert.Equal(isOff ? 0 : 1, cleared);
    }

    [Fact]
    public void ByItselfItHasTheIdItsPageGivesItAndNothingToClear()
    {
        var panel = RenderComponent<FilterPanel>(p => p.Add(f => f.CountWords, "Show 28 charts").AddUnmatched("id", "filters"));

        Assert.Equal(("filters", "Filters", "right"), (panel.Find("dialog").Id, panel.Find("h2").TextContent, panel.Find("dialog").GetAttribute("data-side")));
        Assert.Single(panel.FindAll(".foot > .piu-btn"));
    }
}
