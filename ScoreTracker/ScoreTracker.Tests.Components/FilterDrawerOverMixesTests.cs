using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using Xunit;
using Page = Bunit.IRenderedComponent<ScoreTracker.Web.Components.ChartList.FilterDrawer>;

namespace ScoreTracker.Tests.Components;

public sealed class FilterDrawerOverMixesTests : ComponentTestBase
{
    private readonly List<GetFilterOptionsQuery> _asked = [];
    private readonly List<string> _told = [];

    public FilterDrawerOverMixesTests()
    {
        this.RenderInteractive();
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
    }

    private async Task<Page> OpenAsync(string filter, params MixEnum[] mixes)
    {
        var charts = new AMixToFilter().With("Slam S20").With("Bee S21").With("Odin D22")
            .Was("Slam S20", MixEnum.XX, 21).Was("Odin D22", MixEnum.Prex3, 9, LegacySlot.Crazy).LookingAt(mixes);
        charts.Answers(Mediator);
        Mediator.Setup(m => m.Send(It.IsAny<GetFilterOptionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<FilterAsOptions> asked, CancellationToken _) =>
        {
            _asked.Add((GetFilterOptionsQuery)asked);
            return charts.Options("", how: _ => (GetFilterOptionsQuery)asked);
        });
        var drawer = RenderComponent<FilterDrawer>(with => with.Add(d => d.Id, "filters").Add(d => d.Mixes, mixes).Add(d => d.UserId, Guid.NewGuid()).Add(d => d.Filter, filter).Add(d => d.FilterChanged, _told.Add));
        await drawer.Find("dialog#filters").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "filters", Open = true });
        return drawer;
    }

    private static Task UnfoldAsync(Page drawer, FilterPart part) => drawer.Find($"details[data-field={part}]").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = $"{part}", Open = true });

    private static string Read(IElement element) => string.Join(' ', element.Descendents<IText>().SelectMany(text => text.Data.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));

    private static string[] Heads(Page drawer, FilterPart part) => drawer.FindAll($"[data-field={part}] :is(h3, h4, .label)").Select(Read).ToArray();

    [Theory]
    [Trait("Verifies", "CHLIST-016")]
    [InlineData(new[] { MixEnum.Phoenix2 }, "Your scores on Phoenix 2", "What Phoenix 2 did to it", "Nobody has rated the charts of Phoenix 2.", true)]
    [InlineData(new[] { MixEnum.Prex3, MixEnum.XX, MixEnum.Phoenix2 }, "Your scores on the mix it shows", "What its last mix here did to it", "Nobody has rated the charts of these mixes.", false)]
    public async Task ItsWordsAreAboutTheMixOrAboutTheOneEachChartShows(MixEnum[] mixes, string scores, string change, string unrated, bool hasUpdates)
    {
        var drawer = await OpenAsync("", mixes);
        await UnfoldAsync(drawer, FilterPart.ThroughTheMixes);
        await UnfoldAsync(drawer, FilterPart.HowHard);

        Assert.Equal([scores], Heads(drawer, FilterPart.YourScores));
        Assert.Contains(change, Heads(drawer, FilterPart.ThroughTheMixes));
        Assert.Equal(unrated, Read(drawer.Find("details[data-field=HowHard] .fd-says")));
        Assert.Equal(hasUpdates, drawer.FindAll(".fd-upto").Count == 1);
        Assert.Equal(mixes, _asked[^1].Mixes);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task UnderALevelStandsAButtonForTheChartsThatHadItOnceAndASecondPressTakesItBack()
    {
        var drawer = await OpenAsync("level = S21", MixEnum.Prex3, MixEnum.XX, MixEnum.Phoenix2);
        Assert.Equal(("Add the ones that were S21 once +1", "false"), Ever());

        await drawer.Find(".fd-ever").ClickAsync(new MouseEventArgs());

        Assert.Equal(("everLevel = S21", "Show 2 charts"), (Assert.Single(_told), Read(drawer.Find(".foot > [data-kind=primary]"))));
        Assert.Equal(("At any time in its life", "true"), Ever());
        Assert.Equal("S21", drawer.Find(".piu-levelmap").GetAttribute("data-holds"), ignoreCase: true);
        Assert.Empty(drawer.FindAll(".fd-beyond"));

        await drawer.Find(".fd-ever").ClickAsync(new MouseEventArgs());
        Assert.Equal("level = S21", _told[^1]);

        Assert.Empty((await OpenAsync("song = 'Slam'", MixEnum.Phoenix2)).FindAll(".fd-ever"));

        (string, string?) Ever() => (Read(drawer.Find(".fd-ever")), drawer.Find(".fd-ever").GetAttribute("aria-pressed"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public async Task OverMixesFromBeforeExceedAloneThereIsNoMapAndTheirNamesStandThere()
    {
        var drawer = await OpenAsync("", MixEnum.Prex2, MixEnum.Prex3);

        Assert.Empty(drawer.FindAll(".piu-levelmap"));
        Assert.Contains("Crazy 1", drawer.FindAll("[data-field=Level] .piu-chip").Select(Read));
    }
}
