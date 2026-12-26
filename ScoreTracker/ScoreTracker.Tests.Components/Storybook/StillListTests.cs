using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Frame;
using ScoreTracker.Tests.Components.Library;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class StillListTests : ComponentTestBase
{
    [Fact]
    public void AnOpenListThatIsDrawnSaysWhatTheRowsOfARealOneSay()
    {
        this.RenderInteractive();
        Choice<string>[] rows = [new("s22", "S22") { Note = "73 charts" }, new("d23", "D23"), new("ls", "Lost") { Disabled = true, Why = "Nobody kept it." }];

        var real = RenderComponent<Select<string>>(p => p.Add(s => s.Label, "Board").Add(s => s.Items, rows).Add(s => s.Value, "d23")).FindAll("option");
        var drawn = RenderComponent<StillList<string>>(p => p.Add(s => s.Label, "Board").Add(s => s.Items, rows).Add(s => s.Value, "d23")).FindAll("[role=option]");

        Assert.Equal(real.Select(row => row.TextContent), drawn.Select(row => row.TextContent));
        Assert.Equal(real.Select(row => row.HasAttribute("data-on")), drawn.Select(row => row.HasAttribute("data-on")));
        Assert.Equal(real.Select(row => row.HasAttribute("disabled")), drawn.Select(row => row.GetAttribute("aria-disabled") == "true"));
    }
}
