using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LineMapTests : ComponentTestBase
{
    private static readonly MapLine Directory = new("directory", "Directory", LineKind.Broken, "/tool#directory") { Tone = Tone.Danger, State = "Turned down".Drawn(), Note = "It has no source".Drawn() };
    private static readonly MapLine Links = new("links", "Invite links", LineKind.Picked, "/tool/players") { State = "2 open".Drawn() };
    private static readonly MapLine Key = new("key", "production", LineKind.Picked, "/tool/api") { Icon = IconName.Key, IconLabel = "Key", Code = "…9f3e", Back = true, Bars = [new(3), new(1, 1)] };

    [Fact]
    [Trait("Verifies", "WIRE-001")]
    public void StopsAndLinesAreLinksInTheOrderTheyRunAndTheLinesThemselvesAreLeftOut()
    {
        var map = Map();

        Assert.Equal(["/tool/players", "/tool#directory", "/tool/players", "/tool/insights", "/tool/api"], map.FindAll("a").Select(link => link.GetAttribute("href")));
        Assert.Equal(["How players come in", "Between"], map.FindAll("ul").Select(list => list.GetAttribute("aria-label")));
        Assert.Equal("true", map.Find("svg.piu-lines").GetAttribute("aria-hidden"));
        Assert.Equal("Key", map.Find("[data-strand=key] .name svg").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "WIRE-002")]
    public void WhatALineMeansStandsInWordsBesideIt()
    {
        var line = Map().Find("[data-strand=directory]");

        Assert.Equal(("broken", "danger"), (line.GetAttribute("data-wire"), line.GetAttribute("data-tone")));
        Assert.Equal(["Directory", "Turned down", "It has no source"], new[] { ".name", ".now", ".note" }.Select(part => line.QuerySelector(part)!.TextContent));
    }

    [Theory]
    [InlineData("directory", "in", 1)]
    [InlineData("links", "in", 2)]
    [InlineData("key", "out", 4)]
    [InlineData("directory links", "in", 2)]
    [InlineData("", "all", 5)]
    public void WhatALineShowsFollowsTheLastOneThatIsOpenOrTheWholeMap(string open, string side, int place)
    {
        var shows = Map(open.Split(' ')).Find(".shows");

        Assert.Equal((side, $"--row:5;--at:{place}"), (shows.GetAttribute("data-of"), shows.GetAttribute("style")));
        Assert.Equal(open, string.Join(' ', Map(open.Split(' ')).FindAll("[data-strand][aria-current=true]").Select(line => line.GetAttribute("data-strand"))));
    }

    private IRenderedComponent<LineMap> Map(params string[] open) => RenderComponent<LineMap>(p => p.Add(m => m.Label, "The lines of Arrow Almanac")
        .Add(m => m.Start, new MapStop("players") { Figure = "24", Href = "/tool/players", Opens = "Ways in" }).Add(m => m.Middle, new MapStop("PIU Scores") { Href = "/tool/insights" }).Add(m => m.End, new MapStop("Your tool"))
        .Add(m => m.In, new[] { Directory, Links }.Select(line => line with { Current = open.Contains(line.Id) }).ToArray()).Add(m => m.Out, [Key with { Current = open.Contains(Key.Id) }])
        .Add(m => m.InLabel, "How players come in").Add(m => m.OutLabel, "Between").AddChildContent("What it shows"));
}

internal static class DrawnWords
{
    public static Microsoft.AspNetCore.Components.RenderFragment Drawn(this string words) => builder => builder.AddContent(0, words);
}
