using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class UpdatePageTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();

    public UpdatePageTests()
    {
        Services.AddScoped<ShellContext>();
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<DetailsOverAPage>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
    }

    private static UpdateInShort Beside(string name, bool isTheRelease = false) => new(new VersionStamp(Phoenix2, name, null, 10), isTheRelease, 1, 1, []);

    private static SongWithCharts Song(string name, int level) => new(ASong(name, "Somebody"), [AChart(ASong(name, "Somebody"), ChartType.Double, Phoenix2, null, On(Phoenix2, level)).Chart]) { Credit = By("Somebody") };

    private static UpdatePage ThePage(int newSongs = 4, int olderSongs = 17, DateOnly? day = null) => new(new VersionStamp(Phoenix2, "1.02.0", day, 30),
        Enumerable.Range(1, newSongs).Select(at => Song($"New {at}", 20)).ToArray(), Enumerable.Range(1, olderSongs).Select(at => Song($"Older {at}", 27)).ToArray())
    {
        NeverSeenBefore = 96, Hardest = Song("DROP FRONT!ER", 27).Charts[0], Before = Beside("1.00.0", true), After = Beside("1.03.0")
    };

    private IRenderedComponent<AnUpdate> Open(UpdateAtAnAddress found, string address = "phoenix-2", string update = "1.02.0")
    {
        Mediator.Setup(m => m.Send(It.Is<GetUpdatePageQuery>(asked => asked.Mix == Phoenix2 && asked.Update == update), It.IsAny<CancellationToken>())).ReturnsAsync(found);
        return RenderComponent<AnUpdate>(p => p.Add(a => a.Address, address).Add(a => a.Update, update).AddCascadingValue<HttpContext>(_request));
    }

    private static string Read(IElement? element) => string.Join(' ', (element?.TextContent ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "MIXPAGE-008")]
    public void AnUpdateSaysWhatItBroughtTheHardestOfItAndWhatStandsAroundIt()
    {
        var page = Open(new UpdateAtAnAddress(ThePage(day: new DateOnly(2026, 10, 15))));

        Assert.Equal(("Phoenix 2 v1.02.0", "Mixes/Phoenix 2"), (Read(page.Find("h1")), Read(page.Find(".sp-way"))));
        Assert.Equal("4 new songs. New charts for 17 older songs. The hardest is DROP FRONT!ER D27.", Read(page.Find(".lead")));
        Assert.Equal(("/Charts/phoenix-2/drop-fronter/d27", "Phoenix2"), (page.Find(".lead a").GetAttribute("href"), page.Find(".lead a").GetAttribute("data-mix")));
        Assert.Equal(["Oct 15, 2026", "21 songs", "21 charts", "96 never seen before"], page.FindAll(".sp-facts > span").Select(Read));
        Assert.Equal("/Charts?Filter=version = '1.02.0'", Uri.UnescapeDataString(page.Find(".sp-facts a").GetAttribute("href")!));
        Assert.Equal([("New songs", 4), ("Charts for older songs", 17)], page.FindAll(".mp > section").Select(part => (Read(part.QuerySelector("h2")), part.QuerySelectorAll("article").Length)));
        Assert.Equal([("Before Phoenix 2, release", "/Mixes/phoenix-2"), ("After v1.03.0", "/Mixes/phoenix-2/1.03.0")], page.FindAll(".mp-next > a").Select(beside => (Read(beside), beside.GetAttribute("href")!)));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-008")]
    [InlineData(1, 0, "1 new song. The hardest is DROP FRONT!ER D27.")]
    [InlineData(0, 1, "No new song. New charts for 1 older song. The hardest is DROP FRONT!ER D27.")]
    public void WhatItDidntBringIsntThere(int newSongs, int olderSongs, string says)
    {
        var page = Open(new UpdateAtAnAddress(ThePage(newSongs, olderSongs)));

        Assert.Equal(says, Read(page.Find(".lead")));
        Assert.Equal(["Day unknown", "1 song", "1 chart"], page.FindAll(".sp-facts > span").Take(3).Select(Read));
        Assert.Single(page.FindAll(".mp > section"));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-002")]
    public void WhatAMixCameOutWithLeadsToTheMix()
    {
        var page = Open(new UpdateAtAnAddress(null, IsTheRelease: true), update: "1.00.0");

        Assert.Equal((StatusCodes.Status302Found, "/Mixes/phoenix-2"), (_request.Response.StatusCode, _request.Response.Headers.Location.ToString()));
        Assert.Empty(page.FindAll("h1, h2, b"));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-002")]
    [Trait("Verifies", "PAGE-012")]
    [InlineData("phoenix-2", "2.12.0")]
    [InlineData("no-such-mix", "1.02.0")]
    [InlineData("phoenix-2", "<img src=x>")]
    public void AnUpdateAMixNeverHadSaysSo(string address, string update)
    {
        var page = Open(new UpdateAtAnAddress(null), address, update);

        Assert.Contains("Nothing at this address", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("img, .mp"));
    }
}
