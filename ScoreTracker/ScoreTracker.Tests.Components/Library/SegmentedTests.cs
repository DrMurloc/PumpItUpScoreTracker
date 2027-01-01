using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SegmentedTests : ComponentTestBase
{
    private static readonly Choice<string>[] Periods = [new("d", "Daily"), new("w", "Weekly") { Count = 36 }, new("m", "Monthly") { Disabled = true, Why = "No month has closed yet" }];

    public SegmentedTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-016")]
    public async Task APickShowsWhileThePageIsStillBusyWithItAndGoesBackWhenThePageDoesNotTakeIt()
    {
        var answer = new TaskCompletionSource();
        var set = Draw(p => p.Add(s => s.ValueChanged, EventCallback.Factory.Create<string>(this, _ => answer.Task)));

        var pressed = set.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Weekly" });
        set.WaitForAssertion(() => Assert.Equal("Weekly", Picked(set)));

        answer.SetResult();
        await pressed;
        set.WaitForAssertion(() => Assert.Equal("Daily", Picked(set)));
    }

    [Fact]
    [Trait("Verifies", "LIB-016")]
    public async Task OfTwoPicksThePageIsStillBusyWithTheLastOneStays()
    {
        var answers = new Dictionary<string, TaskCompletionSource> { ["w"] = new(), ["m"] = new() };
        IRenderedComponent<Segmented<string>> set = null!;
        set = Draw(p => p.Add(s => s.ValueChanged, EventCallback.Factory.Create<string>(this, async picked =>
        {
            await answers[picked].Task;
            set.SetParametersAndRender(p => p.Add(s => s.Value, picked));
        })), [new("d", "Daily"), new("w", "Weekly"), new("m", "Monthly")]);

        var first = set.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Weekly" });
        var second = set.FindAll("input")[2].ChangeAsync(new ChangeEventArgs { Value = "Monthly" });
        set.WaitForAssertion(() => Assert.Equal("Monthly", Picked(set)));

        answers["w"].SetResult();
        await first;
        set.WaitForAssertion(() => Assert.Equal("Monthly", Picked(set)));

        answers["m"].SetResult();
        await second;
        set.WaitForAssertion(() => Assert.Equal(("Monthly", "m"), (Picked(set), set.Instance.Value)));
    }

    [Fact]
    public async Task ThePageHearsTheValueAndNotTheWords()
    {
        var heard = new List<string>();
        var set = Draw(p => p.Add(s => s.ValueChanged, EventCallback.Factory.Create<string>(this, heard.Add)));

        await set.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Weekly" });

        Assert.Equal(["w"], heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-017")]
    public void WithAddressesEachAnswerIsALinkAndOneThatIsOffLeadsNowhere()
    {
        var set = Draw(p => p.Add(s => s.ItemHref, period => $"/WeeklyCharts?period={period}"));
        var links = set.FindAll("a");

        Assert.Equal(["/WeeklyCharts?period=d", "/WeeklyCharts?period=w", null], links.Select(link => link.GetAttribute("href")));
        Assert.Equal(["page", null, null], links.Select(link => link.GetAttribute("aria-current")));
        Assert.Equal(("link", "true"), (links[2].GetAttribute("role"), links[2].GetAttribute("aria-disabled")));
        Assert.Empty(set.FindAll("input"));
    }

    [Fact]
    public void WhyOneIsOffIsPrintedAndTheSetIsNamedForAScreenReader()
    {
        var set = Draw(_ => { });

        Assert.Equal("No month has closed yet", set.Find(".piu-why > small").TextContent);
        Assert.Equal(("radiogroup", "Period"), (set.Find(".piu-seg").GetAttribute("role"), set.Find(".piu-seg").GetAttribute("aria-label")));
        Assert.Equal([false, false, true], set.FindAll("input").Select(input => input.HasAttribute("disabled")));
        Assert.Empty(set.FindAll(".piu-field"));
    }

    [Fact]
    public void WithOneAnswerLeftItIsAWordAndNothingToPress()
    {
        var set = Draw(_ => { }, Periods[..1]);

        Assert.Empty(set.FindAll("input, a"));
        Assert.Equal("Period: Daily", set.Find(".piu-h3").TextContent);
    }

    [Fact]
    public void ANoteAboutItComesWithItsNameAbove()
    {
        var set = Draw(p => p.Add(s => s.Note, "It starts again on Monday."));
        var frame = set.Find(".piu-field");

        Assert.Equal("Period", set.Find($"#{frame.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("It starts again on Monday.", set.Find($"#{frame.GetAttribute("aria-describedby")}").TextContent);
        Assert.Null(set.Find(".piu-seg").GetAttribute("role"));
    }

    [Fact]
    public void WhereANoteCanComeTheSetStandsInItsFrameFromTheStart()
    {
        var set = Draw(p => p.Add(s => s.Note, null), Periods[..2]);

        Assert.Equal(("Period", 0), (set.Find(".piu-field > .label").TextContent, set.FindAll(".help").Count));
        Assert.Single(set.FindAll(".piu-field > .piu-seg"));
        Assert.Empty(Draw(_ => { }, Periods[..2]).FindAll(".piu-field"));
    }

    [Theory]
    [InlineData(typeof(Field))]
    [InlineData(typeof(SettingRow))]
    public void InAFieldOrARowItTakesThatNameAndPrintsNone(Type around)
    {
        RenderFragment inside = builder =>
        {
            builder.OpenComponent<Segmented<string>>(0);
            builder.AddComponentParameter(1, "Items", Periods[..2]);
            builder.AddComponentParameter(2, "Value", "d");
            builder.CloseComponent();
        };
        var drawn = RenderComponent<DynamicComponent>(p => p.Add(d => d.Type, around).Add(d => d.Parameters, new Dictionary<string, object> { ["Label"] = "Who can join", ["ChildContent"] = inside }));

        Assert.Equal("Who can join", drawn.Find($"#{drawn.Find(".piu-seg").GetAttribute("aria-labelledby")}").TextContent);
        Assert.Single(drawn.FindAll(".label, .name"));
    }

    [Fact]
    public void ThreeLooksAreIconsWithTheirNamesAndAreRememberedForThePage()
    {
        var looks = RenderComponent<DensitySwitch>(p => p.Add(d => d.RememberAs, "TierLists").Add(d => d.Value, UiDensity.Compact));

        Assert.Equal(["Comfortable", "Compact", "Table"], looks.FindAll("input").Select(input => input.GetAttribute("aria-label")));
        Assert.Equal(["Comfortable", "Compact", "Table"], looks.FindAll("label").Select(label => label.GetAttribute("data-tip")));
        Assert.Equal(("Density", "Density__TierLists"), (looks.Find(".piu-seg").GetAttribute("aria-label"), looks.Find(".piu-seg").GetAttribute("data-remember")));
        Assert.True(looks.FindAll("input")[1].HasAttribute("data-on"));
        Assert.Null(RenderComponent<DensitySwitch>(p => p.Add(d => d.Size, Size.Small)).Find(".piu-seg[data-size=small]").GetAttribute("data-remember"));
    }

    private static string? Picked(IRenderedFragment set) => set.Find("input[data-on]").GetAttribute("value");

    private IRenderedComponent<Segmented<string>> Draw(Action<ComponentParameterCollectionBuilder<Segmented<string>>> more, Choice<string>[]? items = null) => RenderComponent<Segmented<string>>(p =>
    {
        p.Add(s => s.Label, "Period").Add(s => s.Items, items ?? Periods).Add(s => s.Value, "d");
        more(p);
    });
}
