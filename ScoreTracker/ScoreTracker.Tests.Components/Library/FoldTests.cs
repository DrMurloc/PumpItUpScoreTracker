using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FoldTests : ComponentTestBase
{
    [Fact]
    public void ItIsTheBrowsersOwnSoItOpensWithoutTheServer()
    {
        var fold = RenderComponent<Fold>(p => p.Add(f => f.Title, "Recent imports").Add(f => f.Note, "5 imports").AddChildContent("<p>Phoenix 2</p>"));
        var box = fold.Find("details.piu-fold");

        Assert.False(box.HasAttribute("open"));
        Assert.Equal(["Recent imports", "5 imports"], fold.Find("summary > .words").Children.Select(e => e.TextContent));
        Assert.Equal("Phoenix 2", fold.Find("details > .inside > p").TextContent);
    }

    [Theory]
    [InlineData(true, false, null, null)]
    [InlineData(false, true, "Fold__ImportHistory", "march-questions")]
    public void WhatIsSetStandsOnIt(bool open, bool boxed, string? rememberAs, string? oneOpen)
    {
        var box = RenderComponent<Fold>(p => p.Add(f => f.Title, "Older mixes").Add(f => f.Open, open).Add(f => f.Boxed, boxed)
            .Add(f => f.RememberAs, rememberAs).Add(f => f.OneOpen, oneOpen)).Find("details");

        Assert.Equal((open, !boxed, rememberAs, oneOpen), (box.HasAttribute("open"), box.HasAttribute("data-plain"), box.GetAttribute("data-remember"), box.GetAttribute("name")));
    }

    [Fact]
    public async Task WhatIsFetchedLateIsAskedForOnceAtTheFirstOpening()
    {
        var asked = 0;
        var fold = RenderComponent<Fold>(p => p.Add(f => f.Title, "Every play").Add(f => f.OnOpened, EventCallback.Factory.Create(this, () => asked++)));
        var name = fold.Find("details").GetAttribute("data-tells");

        await HearAsync(false);
        Assert.Equal(0, asked);
        await HearAsync(true);
        await HearAsync(false);
        await HearAsync(true);
        Assert.Equal(1, asked);
        return;

        Task HearAsync(bool open) => fold.Find("details").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = name!, Open = open });
    }

    [Fact]
    public void ThePageHearsNothingWhenNothingIsFetched()
    {
        Assert.Null(RenderComponent<Fold>(p => p.Add(f => f.Title, "Older mixes")).Find("details").GetAttribute("data-tells"));
    }
}
