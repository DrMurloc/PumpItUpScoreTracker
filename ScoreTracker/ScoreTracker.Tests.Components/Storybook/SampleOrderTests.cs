using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class SampleOrderTests
{
    private static readonly Column<ChartItem>[] Columns =
    [
        new("Length", item => $"{item.Chart.Song.Duration}") { SortKey = item => item.Chart.Song.Duration }, new("Popularity", item => $"{item.Chart.Level}") { SortKey = item => (int)item.Chart.Level }
    ];

    public static TheoryData<string> Orders => new(SampleOrder.All.Select(order => order.Value));

    [Theory]
    [MemberData(nameof(Orders))]
    public void EveryOrderAListOffersPutsItsChartsInOrderAndTheOtherWayRound(string order)
    {
        var charts = new[] { "Altale D23", "Dancing S20" }.Select(chart => SampleScores.On(chart, MixEnum.Phoenix2)).ToArray();

        var down = charts.By(new SortBy(order, Down: true), Columns);

        Assert.Equal(down.Reverse(), charts.By(new SortBy(order, Down: false), Columns));
    }
}
