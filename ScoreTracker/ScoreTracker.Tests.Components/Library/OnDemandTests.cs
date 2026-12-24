using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class OnDemandTests : ComponentTestBase
{
    [Fact]
    public async Task APieceIsDrawnWhenItIsAskedForOnceAndGoesWhenItIsLeft()
    {
        var pieces = RenderComponent<OnDemand>(p => p.Add(o => o.ChildContent, name => $"<b>{name}</b>"));
        Assert.Empty(pieces.FindAll("[data-for]"));

        await SayAsync(pieces, "odin", true);
        await SayAsync(pieces, "altale", true);
        await SayAsync(pieces, "odin", true);
        Assert.Equal(["odin", "altale"], pieces.FindAll("[data-for]").Select(piece => piece.GetAttribute("data-for")));
        Assert.Equal(["odin", "altale"], pieces.FindAll("[data-for] > b").Select(piece => piece.TextContent));

        await SayAsync(pieces, "odin", false);
        await SayAsync(pieces, "gargoyle", false);
        Assert.Equal("altale", Assert.Single(pieces.FindAll("[data-for]")).TextContent);
    }

    private static Task SayAsync(IRenderedFragment pieces, string name, bool open) =>
        pieces.Find(".piu-ondemand").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = name, Open = open });
}
