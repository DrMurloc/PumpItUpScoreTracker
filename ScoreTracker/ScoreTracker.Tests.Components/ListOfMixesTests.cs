using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;

namespace ScoreTracker.Tests.Components;

public sealed class ListOfMixesTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();
    private GetPeopleListQuery? _counted;

    public ListOfMixesTests()
    {
        Services.AddScoped<ShellContext>();
        Services.AddTransient<ChartListAddressReader>();
        SetRendererInfo(new RendererInfo("Static", false));
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
        Mediator.Setup(m => m.Send(new GetMixListQuery(), It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new MixInAList(Phoenix2, 2026, 686, 4_940, 29, [GoodNight]), new MixInAList(RiseArcade, 2026, 343, 2_460, 0, [GoodNight, ASong("Slam", "Novasonic")]),
            new MixInAList(Nx, 2006, 1, 1, 1, []), new MixInAList(Pro, null, 0, 0, 0, [])
        ]);
        Mediator.Setup(m => m.Send(It.IsAny<GetPeopleListQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<PeopleListPage> asked, CancellationToken _) =>
        {
            _counted = (GetPeopleListQuery)asked;
            return new PeopleListPage([], 227, 1, 9) { EachList = new Dictionary<Listed, int> { [Listed.Charts] = 4_940, [Listed.Songs] = 686, [Listed.SongArtists] = 227, [Listed.StepArtists] = 84, [Listed.Mixes] = 33 } };
        });
    }

    private IRenderedComponent<ListOfMixes> Open(string query = "")
    {
        _request.Request.QueryString = new QueryString(query);
        return RenderComponent<ListOfMixes>(p => p.AddCascadingValue<HttpContext>(_request));
    }

    private static string Read(IElement element) => string.Join(' ', element.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "MIXPAGE-001")]
    public void EachMixHasItsYearHowMuchItHasAndHowMuchOfItIsNewAndOneNobodyHasTheSongsOfSaysSo()
    {
        var mixes = Open();

        Assert.Equal([("2026 Phoenix 2 686 songs, 4,940 charts 29 new", "/Mixes/phoenix-2"), ("2026 Rise Arcade 343 songs, 2,460 charts nothing new", "/Mixes/rise-arcade"), ("2006 NX / New Xenesis 1 song, 1 chart 1 new", "/Mixes/nx-new-xenesis"), ("– Pro Its songs aren’t known yet", "/Mixes/pro")],
            mixes.FindAll(".cl-mixes > li > a").Select(mix => (Read(mix), mix.GetAttribute("href")!)));
        Assert.Equal(["--w:1", "--w:0.0423", "--w:0.5", "--w:0", "--w:0.0015", "--w:0.0015"], mixes.FindAll(".bar > i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal([1, 2, 0], mixes.FindAll(".fan").Select(fan => fan.QuerySelectorAll("img").Length));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-025")]
    public void TheFifthListStandsBesideTheOthersWithNothingAskedOfIt()
    {
        var mixes = Open();

        Assert.Equal([("Charts4,940", "/Charts"), ("Songs686", "/Songs"), ("Song Artists227", "/Artists"), ("Step Artists84", "/StepArtists?"), ("Mixes33", "/Mixes")], mixes.FindAll(".cl-tabs > a").Select(tab => (Read(tab), tab.GetAttribute("href")!)));
        Assert.Equal("Mixes", Read(mixes.FindAll("h1").Single()));
        Assert.Empty(mixes.FindAll("input, .piu-mixbar, .cl-tools"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-025")]
    public void WhatWasAskedBeforeStaysInTheWaysToTheOtherListsAndInTheirNumbers()
    {
        var mixes = Open("?Mixes=xx&Text=slam&Filter=level+%3D+S18&Sort=Name~back&Page=7");

        Assert.Equal(["/Charts?Mixes=xx&Text=slam&Filter=level = S18", "/Songs?Mixes=xx&Text=slam&Filter=level = S18", "/Artists?Mixes=xx&Text=slam&Filter=level = S18", "/StepArtists?Mixes=xx&Text=slam&Filter=level = S18", "/Mixes?Mixes=xx&Text=slam&Filter=level = S18"],
            mixes.FindAll(".cl-tabs > a").Select(tab => Uri.UnescapeDataString(tab.GetAttribute("href")!).Replace('+', ' ')));
        Assert.Equal(("slam", "level = S18", XX), (_counted!.Text, _counted.Filter, _counted.Mixes.Single()));
        Assert.Equal(4, mixes.FindAll(".cl-mixes > li").Count);
    }
}
