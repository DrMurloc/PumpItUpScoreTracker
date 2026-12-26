using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChoiceChipsTests : ComponentTestBase
{
    private static readonly Choice<string>[] Types = [new("a", "Arcade") { Count = 44 }, new("s", "Short cut"), new("f", "Full song") { Disabled = true }, new("r", "Remix") { Count = 0 }];

    private readonly List<string> _heard = [];

    public ChoiceChipsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task APressSendsTheWholeSet()
    {
        var chips = Draw(["a"]);

        await chips.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        await chips.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = false });

        Assert.Equal(["a s", ""], _heard);
    }

    [Theory]
    [InlineData(0, "a r s")]
    [InlineData(1, "f")]
    public async Task AllAndNoneLeaveWhatIsOffAsItIs(int button, string then)
    {
        var chips = Draw(button == 0 ? [] : ["a", "f"], p => p.Add(c => c.AllAndNone, true));

        await chips.FindAll(".all > button")[button].ClickAsync(new MouseEventArgs());

        Assert.Equal([then], _heard);
    }

    [Fact]
    public async Task OneButtonForAListTakenWholeTicksEveryOneAndPressedAgainUnticksThem()
    {
        var chips = Draw(["a"], p => p.Add(c => c.All, "All 4"));
        Assert.Equal(("false", "on"), (chips.Find(".all > button").GetAttribute("aria-pressed"), chips.Find(".all > button").GetAttribute("data-turns")));
        await chips.Find(".all > button").ClickAsync(new MouseEventArgs());

        chips.SetParametersAndRender(p => p.Add(c => c.Values, new HashSet<string> { "a", "s", "r" }));
        Assert.Equal(("true", "off"), (chips.Find(".all > button").GetAttribute("aria-pressed"), chips.Find(".all > button").GetAttribute("data-turns")));
        await chips.Find(".all > button").ClickAsync(new MouseEventArgs());

        Assert.Equal(["a r s", ""], _heard);
    }

    [Fact]
    public async Task WhereOneStaysTheLastOneIsNeverTakenFromThePage()
    {
        var chips = Draw(["a"], p => p.Add(c => c.OneStays, true).Add(c => c.AllAndNone, true));

        await chips.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = false });

        Assert.Empty(_heard);
        Assert.Equal(["All"], chips.FindAll(".all > button").Select(button => button.TextContent));
        Assert.True(chips.FindAll("input")[0].HasAttribute("data-on"));
    }

    [Theory]
    [InlineData("a s r", "a")]
    [InlineData("a s r f", "f")]
    public async Task WhereOneStaysAllPressedAgainLeavesTheFirstOneOrOneThatIsOff(string picked, string stays)
    {
        var chips = Draw(picked.Split(' '), p => p.Add(c => c.OneStays, true).Add(c => c.All, "All 4"));

        await chips.Find(".all > button").ClickAsync(new MouseEventArgs());

        Assert.Equal([stays], _heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-017")]
    public void WithAddressesEachChipIsALinkAndTheLastOneThatStaysHasNone()
    {
        var chips = Draw(["a"], p => p.Add(c => c.OneStays, true).Add(c => c.ItemHref, type => $"/Charts?type={type}"));
        var links = chips.FindAll("a.piu-chip");

        Assert.Equal([null, "/Charts?type=s", null, "/Charts?type=r"], links.Select(link => link.GetAttribute("href")));
        Assert.Equal(["true", null, null, null], links.Select(link => link.GetAttribute("aria-current")));
        Assert.Equal([true, false, false, false], links.Select(link => link.HasAttribute("data-stays")));
        Assert.Empty(chips.FindAll("input, .all"));
    }

    [Fact]
    public void ALongSetIsInGroupsWithTheirNamesAndABadgeHasTheColorOfItsKind()
    {
        Choice<string>[] badges = [new("b", "Brackets") { Group = "Brackets", Dot = SkillKind.Brackets }, new("t", "Twists") { Group = "Twists", Dot = SkillKind.Twists }, new("r", "Bracket Runs") { Group = "Brackets", Dot = SkillKind.Brackets }];
        var chips = RenderComponent<ChoiceChips<string>>(p => p.Add(c => c.Label, "Badges").Add(c => c.Items, badges));

        Assert.Equal(["Brackets: Brackets, Bracket Runs", "Twists: Twists"], chips.FindAll(".of").Select(group => $"{chips.Find($"#{group.GetAttribute("aria-labelledby")}").TextContent}: {string.Join(", ", group.QuerySelectorAll(".piu-chip").Select(chip => chip.TextContent))}"));
        Assert.All(chips.FindAll(".dot"), dot => Assert.StartsWith("--dot:var(--badgecat-", dot.GetAttribute("style")));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void APictureInPlaceOfTheWordsIsReadAsTheWordsAndNothingBehindOneStepsBack()
    {
        var chips = RenderComponent<ChoiceChips<string>>(p => p.Add(c => c.Label, "Plate").Add(c => c.Items, [new("pg", "Perfect Game") { Picture = b => b.AddMarkupContent(0, "<img alt=\"\" />") }, Types[3]]));

        Assert.Equal("Perfect Game", chips.Find(".piu-chip > .piu-hide").TextContent);
        Assert.Equal("true", chips.Find(".pic").GetAttribute("aria-hidden"));
        Assert.Equal([false, true], chips.FindAll(".piu-chip").Select(chip => chip.HasAttribute("data-zero")));
        Assert.False(chips.FindAll("input")[1].HasAttribute("disabled"));
    }

    private IRenderedComponent<ChoiceChips<string>> Draw(string[] picked, Action<ComponentParameterCollectionBuilder<ChoiceChips<string>>>? more = null) => RenderComponent<ChoiceChips<string>>(p =>
    {
        p.Add(c => c.Label, "Song type").Add(c => c.Items, Types).Add(c => c.Values, picked.ToHashSet()).Add(c => c.ValuesChanged, EventCallback.Factory.Create<IReadOnlySet<string>>(this, now => _heard.Add(string.Join(' ', now.Order()))));
        more?.Invoke(p);
    });
}
