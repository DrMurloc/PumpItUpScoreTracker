using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartNameTests : ComponentTestBase
{
    [Fact]
    public void ItLeadsToItsChartWithItsBubbleItsPictureAndItsName()
    {
        var name = Draw(p => p.Add(n => n.Note, "Gram"));
        var link = name.Find("a.piu-chartname");

        Assert.Equal(SampleCharts.Odin.CanonicalPath(), link.GetAttribute("href"));
        Assert.Equal("Double 23", link.QuerySelector("img.piu-bubble")!.GetAttribute("alt"));
        Assert.NotNull(link.QuerySelector("img.piu-jacket"));
        Assert.Equal(("Odin", "no", "Gram"), (name.Find(".who > .name").TextContent, name.Find(".name").GetAttribute("translate"), name.Find(".who > .note").TextContent));
    }

    [Fact]
    public void InsideSomethingThatIsPressedItIsNoLinkAndInASentenceItHasNoPicture()
    {
        var name = Draw(p => p.Add(n => n.Plain, true).Add(n => n.ShowPicture, false).Add(n => n.Size, Size.Small));

        Assert.Empty(name.FindAll("a, .piu-jacket, .note"));
        Assert.Equal("small", name.Find("span.piu-chartname").GetAttribute("data-size"));
    }

    private IRenderedComponent<ChartName> Draw(Action<ComponentParameterCollectionBuilder<ChartName>> more) => RenderComponent<ChartName>(p =>
    {
        p.Add(n => n.Chart, SampleCharts.Odin).Add(n => n.Mix, MixEnum.Phoenix2);
        more(p);
    });
}
