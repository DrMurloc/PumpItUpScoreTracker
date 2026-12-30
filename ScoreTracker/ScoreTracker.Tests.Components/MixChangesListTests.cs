using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Tools;
using Xunit;
using Chart = ScoreTracker.SharedKernel.Models.Chart;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class MixChangesListTests : ComponentTestBase
{
    public MixChangesListTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<MixChanges>();
        UiSettings.Setup(s => s.GetSelectedMix()).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetMixDiffQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetMixDiffQuery q, CancellationToken _) => MixDiffRecord.Empty(q.From, q.To));
    }

    private static Chart Make(string song, ChartType type, int level, MixEnum mix, int? noteCount = 1000)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Doin", Bpm.From(180, 180)),
            type, level, mix, null, noteCount);
    }

    private static MixDiffMoveRecord Move(string song, ChartType type, int from, int to)
    {
        var before = Make(song, type, from, MixEnum.Phoenix);
        return new MixDiffMoveRecord(before, before with { Level = to, Mix = MixEnum.Phoenix2 });
    }

    private static MixDiffSongRecord SongOf(params Chart[] charts) => new(charts[0].Song, charts);

    private IRenderedComponent<MixChangesPage> RenderPair(MixDiffRecord diff)
    {
        Mediator.Setup(m => m.Send(new GetMixDiffQuery(MixEnum.Phoenix, MixEnum.Phoenix2),
            It.IsAny<CancellationToken>())).ReturnsAsync(diff);
        return RenderComponent<MixChangesPage>(p => p
            .Add(c => c.FromSlug, "phoenix")
            .Add(c => c.ToSlug, "phoenix-2"));
    }

    private static string[] Texts(IParentNode scope, string selector) =>
        scope.QuerySelectorAll(selector).Select(Words).ToArray();

    private static string Words(IElement element) =>
        string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "MIXDIFF-016")]
    public void EveryReratedChartIsListedUnderItsOldFolder()
    {
        var page = RenderPair(MixDiffRecord.Empty(MixEnum.Phoenix, MixEnum.Phoenix2) with
        {
            Rerated = new[]
            {
                Move("Conflict", ChartType.Double, 25, 24),
                Move("Iolite Sky", ChartType.Double, 20, 21),
                Move("Uranium", ChartType.CoOp, 2, 3),
                Move("Vacuum", ChartType.Single, 21, 20),
                Move("Wedding Crashers", ChartType.Double, 20, 19)
            }
        });

        page.HasWhatItsScriptLooksFor(".mc > .mc-lists[data-plain-list] li a", "script[src*='js/plain-list.js']");
        Assert.Equal(new[] { "Re-rated" }, Texts(page.Find(".mc-lists"), "h2"));
        Assert.Equal(new[] { "S21 folder", "D20 folder", "D25 folder", "CoOp ×2 folder" },
            Texts(page.Find(".mc-lists"), "h3"));
        var folder = page.FindAll(".mc-fgroup")[1];
        Assert.Equal(new[] { "Iolite Sky D20 → D21", "Wedding Crashers D20 → D19" }, Texts(folder, "li"));
        Assert.Equal("/Charts/phoenix-2/iolite-sky/d21", folder.QuerySelector("li a")!.GetAttribute("href"));
        Assert.Equal(5, page.FindAll(".mc-lists a").Count);
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-016")]
    public void WhatArrivedLeftAndWasResteppedFollowsWithALinkPerChart()
    {
        var restepped = Make("Iolite Sky", ChartType.Double, 20, MixEnum.Phoenix);
        var page = RenderPair(MixDiffRecord.Empty(MixEnum.Phoenix, MixEnum.Phoenix2) with
        {
            ArrivedSongs = new[]
            {
                SongOf(Make("Freedom Dive", ChartType.Single, 22, MixEnum.Phoenix2),
                    Make("Freedom Dive", ChartType.Double, 24, MixEnum.Phoenix2))
            },
            AddedCharts = new[] { Make("Conflict", ChartType.Double, 26, MixEnum.Phoenix2) },
            DepartedSongs = new[] { SongOf(Make("Nxde", ChartType.Single, 17, MixEnum.Phoenix)) },
            RemovedCharts = new[] { Make("Bee", ChartType.Single, 12, MixEnum.Phoenix) },
            Restepped = new[]
            {
                new MixDiffMoveRecord(restepped, restepped with { Mix = MixEnum.Phoenix2, NoteCount = 1012 })
            }
        });

        var lists = page.FindAll(".mc-list");
        Assert.Equal(new[] { "Arrived", "Left", "Note Counts" }, Texts(page.Find(".mc-lists"), "h2"));
        Assert.Equal(new[] { "Freedom Dive" }, Texts(lists[0], ".mc-song .mc-name"));
        Assert.Equal(new[] { "S22", "D24" }, Texts(lists[0], ".mc-song a"));
        Assert.Equal(new[] { "1 charts added to songs that were already here" }, Texts(lists[0], "h3"));
        Assert.Equal(new[]
        {
            "/Charts/phoenix-2/freedom-dive/s22", "/Charts/phoenix-2/freedom-dive/d24",
            "/Charts/phoenix-2/conflict/d26"
        }, lists[0].QuerySelectorAll("a").Select(a => a.GetAttribute("href")));
        Assert.Equal(new[] { "1 charts removed from songs that stayed" }, Texts(lists[1], "h3"));
        Assert.Equal(new[] { "/Charts/phoenix/nxde/s17", "/Charts/phoenix/bee/s12" },
            lists[1].QuerySelectorAll("a").Select(a => a.GetAttribute("href")));
        Assert.Equal(new[] { "Iolite Sky D20 1,000 → 1,012" }, Texts(lists[2], "li"));
        Assert.Equal("/Charts/phoenix-2/iolite-sky/d20", lists[2].QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-004")]
    [Trait("Verifies", "MIXDIFF-016")]
    public void APairWithNothingBetweenItSaysSoEvenWhenANoteCountChanged()
    {
        var restepped = Make("Iolite Sky", ChartType.Double, 20, MixEnum.Phoenix);
        var page = RenderPair(MixDiffRecord.Empty(MixEnum.Phoenix, MixEnum.Phoenix2) with
        {
            Restepped = new[]
            {
                new MixDiffMoveRecord(restepped, restepped with { Mix = MixEnum.Phoenix2, NoteCount = 1012 })
            }
        });

        Assert.Equal("Nothing changed between these two mixes.", Words(page.Find(".mc-lists")));
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-004")]
    [Trait("Verifies", "MIXDIFF-016")]
    public void AMixAgainstItselfAsksForTwoDifferentOnes()
    {
        var page = RenderComponent<MixChangesPage>(p => p
            .Add(c => c.FromSlug, "phoenix-2")
            .Add(c => c.ToSlug, "phoenix-2"));

        Assert.Equal("Pick two different mixes.", Words(page.Find(".mc-lists")));
    }

    [Theory]
    [InlineData("XX", "Phoenix", "XX", "Phoenix")]
    [InlineData(null, null, "Rise", "Phoenix 2")]
    [InlineData("phoenix", "no-such-mix", "Rise", "Phoenix 2")]
    [Trait("Verifies", "MIXDIFF-001")]
    [Trait("Verifies", "MIXDIFF-002")]
    public void TheHeadingNamesThePairTheAddressStandsFor(string? fromSlug, string? toSlug, string from, string to)
    {
        var page = RenderComponent<MixChangesPage>(p => p
            .Add(c => c.FromSlug, fromSlug)
            .Add(c => c.ToSlug, toSlug));

        Assert.Equal("Mix Changes", Words(page.Find("h1")));
        Assert.Equal($"Every chart that moved, arrived, or left between {from} and {to}.", Words(page.Find(".mc-sub")));
    }
}
