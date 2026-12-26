using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PatienceCardTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-015")]
    public void AnImportThatSavedSixtyOfOneHundredTwentySaysSoWithABarHalfFull()
    {
        var card = Counted("60 of 120 charts", .5);
        var bar = card.Find("[role=progressbar]");

        Assert.Equal("Saving what’s new", card.Find($"#{card.Find("section").GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal(("60 of 120 charts", "60"), (card.Find(".far").TextContent, card.Find(".far > b").TextContent));
        Assert.Equal(("50", "--v:0.5"), (bar.GetAttribute("aria-valuenow"), bar.FirstElementChild!.GetAttribute("style")));
    }

    [Fact]
    [Trait("Verifies", "LIB-015")]
    public void TheBarNeverGoesBack()
    {
        var card = Counted("60 of 120 charts", .5);

        card.SetParametersAndRender(p => p.Add(c => c.Note, "Page 2 of 9").Add(c => c.Progress, .2));

        Assert.Equal(("Page 2 of 9", "50"), (card.Find(".far").TextContent, card.Find("[role=progressbar]").GetAttribute("aria-valuenow")));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [Trait("Verifies", "LIB-015")]
    public void WhileItsTotalIsNotKnownThereIsNoBarAndThenOneThatIsRight(int saved, int all)
    {
        var card = Counted($"{saved} of {all}", saved / (double)all);
        Assert.Equal(($"{saved} of {all}", 0), (card.Find(".text > .note").TextContent, card.FindAll("[role=progressbar]").Count));

        card.SetParametersAndRender(p => p.Add(c => c.Note, "30 of 120").Add(c => c.Progress, 30 / 120d));

        Assert.Equal(("30 of 120", "25"), (card.Find(".far").TextContent, card.Find("[role=progressbar]").GetAttribute("aria-valuenow")));
    }

    [Fact]
    [Trait("Verifies", "LIB-015")]
    public void WithNothingToCountItSaysWhatItDoesAndWhyAndALineThatTakesTurns()
    {
        var card = RenderComponent<PatienceCard>(p => p.Add(c => c.Title, "Working out your peers").Add(c => c.Note, "This reads a few hundred players at your level."));
        var line = card.Find("[data-lines]");

        Assert.Equal(("Working out your peers", "This reads a few hundred players at your level."), (card.Find("[role=status]").TextContent, card.Find(".text > .note").TextContent));
        Assert.Contains(line.TextContent, line.GetAttribute("data-lines")!.Split('|'));
        Assert.Equal((12, "true"), (line.GetAttribute("data-lines")!.Split('|').Length, line.GetAttribute("aria-hidden")));
        Assert.Empty(card.FindAll("[role=progressbar]"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "LIB-015")]
    public void ItSaysThatThePageCanBeLeftOnlyWhenThatIsTrue(bool canLeave)
    {
        var card = RenderComponent<PatienceCard>(p => p.Add(c => c.Title, "Reading your scores").Add(c => c.CanLeave, canLeave));

        Assert.Equal(canLeave, card.Markup.Contains("You can leave this page.", StringComparison.Ordinal));
        Assert.Equal("No connection. The server goes on, and this picks up where it is.", card.Find(".gone").TextContent);
    }

    [Fact]
    public void WhatHasComeInAndAWayToStopStandInItOnceThereIsSomething()
    {
        var empty = Counted("1 of 9", .1);
        var full = RenderComponent<PatienceCard>(p => p.Add(c => c.Title, "Saving your spreadsheet").AddChildContent("3 lines couldn’t be read").Add(c => c.Actions, "<button>Stop</button>"));

        Assert.Empty(empty.FindAll(".in, .piu-actions"));
        Assert.Equal(("3 lines couldn’t be read", "Stop"), (full.Find(".in").TextContent, full.Find(".piu-actions").TextContent));
    }

    private IRenderedComponent<PatienceCard> Counted(string far, double progress) =>
        RenderComponent<PatienceCard>(p => p.Add(c => c.Title, "Saving what’s new").Add(c => c.Note, far).Add(c => c.Progress, progress));
}
