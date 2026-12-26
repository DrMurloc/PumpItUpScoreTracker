using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MixPickerTests : ComponentTestBase
{
    private readonly List<MixEnum?> _heard = [];

    public MixPickerTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public void EveryMixIsInTheListOnceTheNewestFirst()
    {
        Assert.Equal(Enum.GetValues<MixEnum>().Order(), Mixes.All.Order());
        Assert.Equal([MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade, MixEnum.Phoenix, MixEnum.XX], Mixes.Primary);
    }

    [Fact]
    public async Task UpToThreeStandSideBySideInTheSitesOrderAndOneThatIsOffSaysWhy()
    {
        var picker = Draw([MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2], MixEnum.Phoenix2, p => p.Add(m => m.IsOff, mix => mix == MixEnum.XX).Add(m => m.WhyOff, mix => $"{mix.GetName()} has no official import."));
        var cells = picker.FindAll(".cell > input");

        Assert.Equal(["Phoenix 2", "Phoenix", "XX"], picker.FindAll(".cell > .name").Select(name => name.TextContent));
        Assert.Equal((true, "XX has no official import."), (cells[2].HasAttribute("disabled"), picker.Find($"#{cells[2].GetAttribute("aria-describedby")}").TextContent));

        await cells[1].ChangeAsync(new ChangeEventArgs { Value = "Phoenix" });
        Assert.Equal([MixEnum.Phoenix], _heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public async Task MoreOpenAListAndTheOlderOnesAreInTheirGroupsBehindOneRow()
    {
        var picker = Draw(Mixes.All, MixEnum.Phoenix);
        var button = picker.Find("button.open");

        Assert.Equal(["Mix", "Phoenix"], button.GetAttribute("aria-labelledby")!.Split(' ').Select(id => picker.Find(id == button.Id ? $"#{id} > .name" : $"#{id}").TextContent));
        Assert.Equal((33, 28, 7), (picker.FindAll("[role=menuitemradio]").Count, picker.FindAll("button.old[hidden][disabled]").Count, picker.FindAll("p.old[hidden]").Count));
        Assert.Equal("Phoenix", picker.Find("[aria-checked=true]").GetAttribute("data-mix-is"));
        Assert.Equal("false", picker.Find("[data-more]").GetAttribute("aria-expanded"));

        await picker.Find("select").ChangeAsync(new ChangeEventArgs { Value = "Prime2" });
        Assert.Equal([MixEnum.Prime2], _heard);

        picker.SetParametersAndRender(p => p.Add(m => m.Value, MixEnum.Prime2));
        Assert.Equal((0, "true"), (picker.FindAll("button.old[hidden]").Count, picker.Find("[data-more]").GetAttribute("aria-expanded")));
        Assert.Equal("Prime 2", picker.Find(".open > .name").TextContent);
    }

    [Fact]
    public void OneThatIsOffAmongTheOlderOnesSaysWhyToo()
    {
        var picker = Draw(Mixes.All, MixEnum.Phoenix, p => p.Add(m => m.IsOff, mix => mix is MixEnum.XX or MixEnum.Prime2).Add(m => m.WhyOff, mix => $"{mix.GetName()} has no charts here."));

        Assert.Equal(["XX has no charts here.", "Prime 2 has no charts here."], picker.FindAll("[role=menuitemradio][aria-disabled=true] small").Select(why => why.TextContent));
        Assert.Equal(["XX", "Prime2"], picker.FindAll("[aria-disabled=true]").Select(row => row.GetAttribute("data-mix-is")));
    }

    [Theory]
    [InlineData("Follow current mix", "Follow current mix (Phoenix\u00a02)", "Phoenix2")]
    [InlineData("All mixes", "All mixes", "every")]
    public async Task NoMixOfItsOwnIsTheFirstRowAndFollowingSaysWhichOneThatIs(string none, string says, string logo)
    {
        var picker = RenderComponent<CascadingValue<MixEnum>>(p => p.Add(c => c.Value, MixEnum.Phoenix2).AddChildContent<MixPicker>(m => m.Add(k => k.Label, "Mix").Add(k => k.Mixes, Mixes.Primary).Add(k => k.NoneWords, none).Add(k => k.Value, null).Add(k => k.ValueChanged, EventCallback.Factory.Create<MixEnum?>(this, _heard.Add))));

        Assert.Equal((says, says), (picker.Find(".open > .name").TextContent, picker.Find("[role=menuitemradio] b").TextContent));
        Assert.Equal([logo], picker.FindAll(".open > .logo:not([hidden])").Select(one => one.GetAttribute("data-of")));

        await picker.Find("select").ChangeAsync(new ChangeEventArgs { Value = "XX" });
        var own = Draw(Mixes.Primary, MixEnum.Phoenix, p => p.Add(m => m.NoneWords, none));
        await own.Find("select").ChangeAsync(new ChangeEventArgs { Value = "" });
        Assert.Equal([MixEnum.XX, null], _heard);
    }

    [Fact]
    public void WithOnlyOneThatMakesSenseThereIsNothingToPick()
    {
        var picker = Draw([MixEnum.RiseArcade], MixEnum.RiseArcade);

        Assert.Equal("Rise Arcade", picker.Find(".only > span:last-child").TextContent);
        Assert.Empty(picker.FindAll("button, input, select"));
    }

    [Fact]
    public void InTheTopBarTheOneYouAreOnIsFirstAndNothingPickedSaysSo()
    {
        var bar = Draw(Mixes.Primary, MixEnum.XX, p => p.Add(m => m.Inline, true));
        Assert.Equal(["XX", "Phoenix2", "Rise", "RiseArcade", "Phoenix"], bar.FindAll("[role=menuitemradio]").Select(row => row.GetAttribute("data-mix-is")));
        Assert.Equal(("Mix", 0), (bar.Find(".piu-hide").TextContent, bar.FindAll(".label").Count));

        var form = Draw(Mixes.Primary, null);
        Assert.Equal("Select a mix", form.Find(".open > .name").TextContent);
        Assert.Empty(form.FindAll(".open > .logo:not([hidden])"));
    }

    private IRenderedComponent<MixPicker> Draw(IReadOnlyList<MixEnum> mixes, MixEnum? value, Action<ComponentParameterCollectionBuilder<MixPicker>>? more = null) => RenderComponent<MixPicker>(p =>
    {
        p.Add(m => m.Label, "Mix").Add(m => m.Mixes, mixes).Add(m => m.Value, value).Add(m => m.ValueChanged, EventCallback.Factory.Create<MixEnum?>(this, _heard.Add));
        more?.Invoke(p);
    });
}
