using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LineBoardTests : ComponentTestBase
{
    public LineBoardTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "WIRE-003")]
    public async Task APullIsToldOnceAndWhatThePageLeavesAsItWasGoesBack()
    {
        var answer = new TaskCompletionSource();
        var page = RenderComponent<Page>(p => p.Add(b => b.Answer, answer.Task));

        var pulled = page.Find(".ends").TriggerEventAsync("onswitched", new SwitchedEventArgs { Ids = ["two", "three", "four"], On = false, Number = 4 });
        page.WaitForAssertion(() => Assert.Equal(["one", "five"], On(page)));
        Assert.Equal("4", page.Find(".ends").GetAttribute("data-picks"));

        answer.SetResult();
        await pulled;
        page.WaitForAssertion(() => Assert.Equal(["one", "three", "five"], On(page)));
        Assert.Equal(["two, three, four off"], page.Instance.Heard);
    }

    [Fact]
    [Trait("Verifies", "WIRE-003")]
    public async Task OnePressIsAPullOverOne()
    {
        var page = RenderComponent<Page>();

        await Switches(page)[1].ChangeAsync(new ChangeEventArgs { Value = false });

        page.WaitForAssertion(() => Assert.Equal(["one", "three", "four", "five"], On(page)));
        Assert.Equal(["two off"], page.Instance.Heard);
    }

    [Fact]
    public async Task ASecondPullKeepsWhatTheFirstOneStillWaitsFor()
    {
        var answer = new TaskCompletionSource();
        var page = RenderComponent<Page>(p => p.Add(b => b.Answer, answer.Task));

        var first = page.Find(".ends").TriggerEventAsync("onswitched", new SwitchedEventArgs { Ids = ["one", "two"], On = false, Number = 1 });
        page.WaitForAssertion(() => Assert.Equal(["three", "four", "five"], On(page)));
        var second = page.Find(".ends").TriggerEventAsync("onswitched", new SwitchedEventArgs { Ids = ["four"], On = false, Number = 2 });
        page.WaitForAssertion(() => Assert.Equal(["three", "five"], On(page)));

        answer.SetResult();
        await Task.WhenAll(first, second);
        page.WaitForAssertion(() => Assert.Equal(["three", "five"], On(page)));
    }

    [Fact]
    [Trait("Verifies", "WIRE-001")]
    public void TheLinesAreLeftOutOfWhatIsReadAloudAndEverySwitchSaysItsOwnWords()
    {
        var page = RenderComponent<Page>();

        var lines = page.Find("svg.piu-lines");
        Assert.Equal(("true", 0), (lines.GetAttribute("aria-hidden"), lines.ChildElementCount));
        Assert.Equal("Who reads", page.Find("section").GetAttribute("aria-label"));
        Assert.Equal(["one can read", "two can read", "three can read", "four can read", "five can read"], Switches(page).Select(each => each.GetAttribute("aria-label")));
        Assert.All(Switches(page), each => Assert.Equal("switch", each.GetAttribute("role")));
    }

    [Fact]
    public void WithoutASwitchAnEndIsADotOrARingOrNothingAtAll()
    {
        Assert.Equal("dot", Look(p => p.Add(e => e.Kind, LineKind.Shared)));
        Assert.Equal("ring", Look(_ => { }));
        Assert.Equal("ring", Look(p => p.Add(e => e.Kind, LineKind.Shared).Add(e => e.Several, true)));
        Assert.Null(Look(p => p.Add(e => e.Blank, true)));
        Assert.Null(Look(p => p.Add(e => e.Kind, LineKind.Shared).Add(e => e.Label, "one can read")));
    }

    private string? Look(Action<ComponentParameterCollectionBuilder<LineEnd>> how) => RenderComponent<LineEnd>(p =>
    {
        p.Add(e => e.Id, "one");
        how(p);
    }).Find(".tap").GetAttribute("data-is");

    private static IReadOnlyList<AngleSharp.Dom.IElement> Switches(IRenderedFragment page) => page.FindAll("input");

    private static IEnumerable<string> On(IRenderedFragment page) => page.FindAll(".piu-lineend:has(input[data-on])").Select(end => end.GetAttribute("data-end")!);

    private sealed class Page : ComponentBase
    {
        private const string Refused = "three";

        private readonly HashSet<string> _off = [];

        [Parameter]
        public Task Answer { get; set; } = Task.CompletedTask;

        public List<string> Heard { get; } = [];

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<LineBoard>(0);
            builder.AddComponentParameter(1, "Label", "Who reads");
            builder.AddComponentParameter(2, "OnSwitch", EventCallback.Factory.Create<SwitchedLines>(this, SaveAsync));
            builder.AddComponentParameter(3, "ChildContent", (RenderFragment)(inside =>
            {
                foreach (var name in new[] { "one", "two", "three", "four", "five" })
                {
                    inside.OpenComponent<LineEnd>(0);
                    inside.AddComponentParameter(1, "Id", name);
                    inside.AddComponentParameter(2, "Kind", (LineKind?)LineKind.Shared);
                    inside.AddComponentParameter(3, "Label", $"{name} can read");
                    inside.AddComponentParameter(4, "Off", _off.Contains(name));
                    inside.CloseComponent();
                }
            }));
            builder.CloseComponent();
        }

        private async Task SaveAsync(SwitchedLines lines)
        {
            Heard.Add($"{string.Join(", ", lines.Ids)} {(lines.On ? "on" : "off")}");
            await Answer;
            foreach (var name in lines.Ids.Where(name => name != Refused))
                if (lines.On) _off.Remove(name);
                else _off.Add(name);
        }
    }
}
