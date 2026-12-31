using System;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TierListChartCardTests : ComponentTestBase
{
    public TierListChartCardTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "PERSTL-013")]
    public void TheProjectedLineNamesWhoseNumberItIs()
    {
        var cut = Render(showProjected: true, projected: 962_400);

        Assert.Contains("962,400", cut.Markup);
        Assert.Contains("projected", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSTL-013")]
    public void AChartNobodyAtYourLevelHasPlayedSaysSoRatherThanGoingBlank()
    {
        var cut = Render(showProjected: true, projected: null);

        Assert.Contains("projected", cut.Markup);
        Assert.DoesNotContain("0", cut.Find(".tier-chart-card-meta").TextContent);
    }

    [Fact]
    [Trait("Verifies", "PERSTL-013")]
    public void TheLineStaysOffWhenTheSwitchIsOff()
    {
        var cut = Render(showProjected: false, projected: 962_400);

        Assert.DoesNotContain("projected", cut.Markup);
        Assert.DoesNotContain("962,400", cut.Markup);
    }

    [Fact]
    public void TheStandingPrintsInTheBodyBesideTheColorItExplains()
    {
        var cut = RenderScored(new PeerStanding(93, 93, 5, 0, 0, Array.Empty<PeerStandingSource>(), null));

        Assert.Contains("#6 of 94 peers", cut.Find(".tier-chart-card-standing").TextContent);
        Assert.Contains("--rarity-sapphire", cut.Find("[data-testid='peer-score']").GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "TIERS-017")]
    public async Task TappingTheScoreDoesNotOpenDetails()
    {
        var opened = 0;
        var cut = RenderScored(new PeerStanding(93, 93, 5, 0, 0, Array.Empty<PeerStandingSource>(), null),
            onOpen: EventCallback.Factory.Create<Guid>(this, _ => opened++));

        await cut.Find("[data-testid='peer-score']").ClickAsync(new MouseEventArgs());

        Assert.Equal(0, opened);
        Assert.Equal("true", cut.Find("[data-testid='peer-score']").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void APrintedValueSharesTheNamesLineSoALongNameStopsWhereTheValueStarts()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.CornerBadge, "+18")
            .Add(x => x.CornerBadgeClass, "pmb-corner-gain"));

        var line = cut.Find(".tier-chart-card-head .tier-chart-card-nameline");
        Assert.Equal("Sarabande", line.QuerySelector(".tier-chart-card-name")!.TextContent);
        var value = line.QuerySelector(".tier-chart-card-corner")!;
        Assert.Equal("+18", value.TextContent.Trim());
        Assert.Contains("pmb-corner-gain", value.ClassName);
        Assert.Empty(cut.FindAll(".tier-chart-card-jacket .tier-chart-card-corner"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-001")]
    public void TheJacketOpensTheChartAndNothingElse()
    {
        var cut = RenderScored(null);

        Assert.DoesNotContain("tier-chart-card-play", cut.Markup);
        Assert.DoesNotContain("jacket-playable", cut.Markup);
    }

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Compact)]
    [Trait("Verifies", "TIERS-017")]
    public async Task ItsPictureIsAButtonOfTheBrowsersOwnSoEnterAndSpacePressIt(UiDensity density)
    {
        var opened = Guid.Empty;
        var chart = ProbeChart();
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, chart)
            .Add(x => x.Density, density)
            .Add(x => x.ShowToDo, false)
            .Add(x => x.OnOpen, id => opened = id));

        await cut.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(chart.Id, opened);
        Assert.Empty(cut.FindAll("[role=button]"));
    }

    [Fact]
    public void TheNameComesBeforeTheScoreInTheReadingOrder()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.ShowName, true)
            .Add(x => x.Score, new RecordedPhoenixScore(Guid.NewGuid(), PhoenixScore.From(972_000), null,
                false, new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero))));

        var head = cut.Find(".tier-chart-card-head").InnerHtml;
        var name = head.IndexOf("tier-chart-card-nameline", StringComparison.Ordinal);
        var score = head.IndexOf("tier-chart-card-scoreline", StringComparison.Ordinal);
        Assert.True(name >= 0 && score >= 0, "the head carries both lines");
        Assert.True(name < score, "the name is read before the score");
    }

    [Fact]
    [Trait("Verifies", "TIERS-015")]
    public void ToDoOutranksAPassOnTheBorder()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.Passed, true)
            .Add(x => x.IsToDo, true));

        Assert.Contains("tier-chart-card-todo", cut.Markup);
        Assert.DoesNotContain("tier-chart-card-pass", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "TIERS-015")]
    public void ToDoOutranksACustomStateBorderToo()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.CustomStateClass, "tier-chart-card-top50")
            .Add(x => x.IsToDo, true));

        Assert.Contains("tier-chart-card-todo", cut.Markup);
        Assert.DoesNotContain("tier-chart-card-top50", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "TIERS-015")]
    public void ACustomStateStillWinsWhenNothingIsFlagged()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.CustomStateClass, "tier-chart-card-top50")
            .Add(x => x.Passed, true));

        Assert.Contains("tier-chart-card-top50", cut.Markup);
        Assert.DoesNotContain("tier-chart-card-pass", cut.Markup);
    }

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Compact)]
    [Trait("Verifies", "TIERS-013")]
    public void OnlyATierListsCardWearsTheRiseWordmark(UiDensity density)
    {
        var chart = ProbeChart(Channel.RiseVol1);

        var tierList = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, chart).Add(x => x.Density, density).Add(x => x.ShowRiseMark, true));
        var elsewhere = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, chart).Add(x => x.Density, density));

        Assert.Equal("Channel: R!SE Vol.1", tierList.Find(".tier-chart-card-jacket .rise-mark").GetAttribute("alt"));
        Assert.DoesNotContain("R!SE", elsewhere.Markup);
    }

    [Fact]
    [Trait("Verifies", "TIERS-013")]
    public void ACompactCardIsOneButtonSoItsLabelNamesTheWordmarkToo()
    {
        var cut = RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart(Channel.RiseVol1))
            .Add(x => x.Density, UiDensity.Compact)
            .Add(x => x.Passed, true)
            .Add(x => x.ShowRiseMark, true));

        Assert.Equal("Sarabande D18 — Passed — Channel: R!SE Vol.1",
            cut.Find(".tier-chart-card-compact").GetAttribute("aria-label"));
    }

    private IRenderedComponent<TierListChartCard> RenderScored(PeerStanding? standing,
        EventCallback<Guid> onOpen = default)
    {
        var chart = ProbeChart();
        var score = new RecordedPhoenixScore(chart.Id, PhoenixScore.From(972_000), null, false,
            new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));

        return RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, chart)
            .Add(x => x.Score, score)
            .Add(x => x.Standing, standing)
            .Add(x => x.OnOpen, onOpen));
    }

    private IRenderedComponent<TierListChartCard> Render(bool showProjected, int? projected)
    {
        return RenderComponent<TierListChartCard>(p => p
            .Add(x => x.Chart, ProbeChart())
            .Add(x => x.ShowProjectedScore, showProjected)
            .Add(x => x.ProjectedScore, projected == null ? null : PhoenixScore.From(projected.Value)));
    }

    private static Chart ProbeChart(Channel? channel = null) =>
        new(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(Name.From("Sarabande"), SongType.Arcade,
                new Uri("https://piuimages.arroweclip.se/probe.png"), TimeSpan.Zero,
                Name.From("Probe"), null, channel),
            ChartType.Double, DifficultyLevel.From(18), MixEnum.Phoenix, null, null);
}
