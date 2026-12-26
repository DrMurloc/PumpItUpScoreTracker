using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ColumnPickerTests : ComponentTestBase
{
    private static readonly Column<ChartItem>[] Six = new[] { "Pass difficulty", "Popularity", "BPM", "Notes per second", "Notes", "Length" }.Select(title => new Column<ChartItem>(title, _ => title)).ToArray();

    public ColumnPickerTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task EachTickIsHeardAtOnceWithAllThatAreTicked()
    {
        IReadOnlySet<string> shown = new HashSet<string> { "Popularity", "Length" };
        var picker = RenderComponent<ColumnPicker<ChartItem>>(p => p.Add(c => c.Columns, Six).Add(c => c.Shown, shown).Add(c => c.ShownChanged, EventCallback.Factory.Create<IReadOnlySet<string>>(this, now => shown = now)));
        Assert.Equal(["Popularity", "Length"], picker.FindAll("[data-column]:has(input[checked])").Select(box => box.GetAttribute("data-column")));

        await picker.Find("[data-column=BPM] input").ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Equal(["BPM", "Length", "Popularity"], shown.Order());

        picker.SetParametersAndRender(p => p.Add(c => c.Shown, shown));
        await picker.Find("[data-column=Length] input").ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Equal(["BPM", "Popularity"], shown.Order());
    }

    [Theory]
    [InlineData(6, 2)]
    [InlineData(5, 1)]
    public void ManyStandInTwoColumns(int count, int groups)
    {
        var picker = RenderComponent<ColumnPicker<ChartItem>>(p => p.Add(c => c.Columns, Six[..count]).Add(c => c.Shown, new HashSet<string>()));

        Assert.Equal((groups, count), (picker.FindAll(".piu-checks").Count, picker.FindAll("[data-column]").Count));
    }
}
