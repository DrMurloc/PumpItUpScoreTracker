using System;
using System.Linq;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Web.Components.MoM;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MoMPaceChartTests : ComponentTestBase
{
    public MoMPaceChartTests() => SetRendererInfo(new RendererInfo("Server", true));

    [Fact]
    [Trait("Verifies", "MOMBRK-015")]
    public void OneDotAndOneSpanPerChartAndTheAverageLine()
    {
        var view = MoMComponentData.Session();

        var cut = RenderComponent<MoMPaceChart>(p => p
            .Add(c => c.Charts, view.Charts)
            .Add(c => c.Window, view.Window));

        var svg = cut.Find("svg.mom-pace");
        Assert.Equal("Points per second across the session", svg.GetAttribute("aria-label"));
        Assert.Equal(3, svg.QuerySelectorAll("circle.dot").Length);
        Assert.Equal(3, svg.QuerySelectorAll("rect.rest").Length);
        Assert.Single(svg.QuerySelectorAll("line.avg"));
        Assert.Contains("avg 10.7", cut.Markup);
        Assert.Contains("Gargoyle - FULL SONG -", cut.Markup);
        Assert.DoesNotContain(",\"", cut.Find("polyline").GetAttribute("points"));
        Assert.Contains("105m", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MOMBRK-015")]
    public void AnEmptySessionStillDrawsTheFrame()
    {
        var cut = RenderComponent<MoMPaceChart>(p => p
            .Add(c => c.Charts, Array.Empty<ScoreTracker.EventCompetition.Contracts.MoMTimedChart>())
            .Add(c => c.Window, TimeSpan.FromMinutes(105)));

        Assert.NotEmpty(cut.FindAll("svg.mom-pace line.grid"));
        Assert.Empty(cut.FindAll("circle.dot"));
    }
}
