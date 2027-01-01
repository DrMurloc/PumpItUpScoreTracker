using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class HangsOnTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "STATLIB-001")]
    public void WhatItHangsOnStandsOverItAndWhatHangsOnItUnderItAndTroubleHasASignWithAWord()
    {
        var part = RenderComponent<HangsOn>(p => p.Add(h => h.Name, "Prices").Add(h => h.Icon, IconName.Calculator)
            .Add(h => h.Needs, [new("Bookings", IconName.Event, "/bookings", "Keeps yesterday’s prices") { Condition = Condition.Broken }, new("Machines", IconName.Game, "/machines", "Goes on without them")])
            .Add(h => h.Feeds, [new("Newsletter", IconName.Sent, "/newsletter", "Has last week’s prices") { Condition = Condition.NeedsALook }]));

        Assert.Equal(["Hangs on", "Bookings", "Machines", "Prices", "When it stops", "Newsletter"], part.FindAll("p, b").Select(each => each.TextContent));
        Assert.Equal(["/bookings", "/machines", "/newsletter"], part.FindAll("a").Select(link => link.GetAttribute("href")));
        Assert.Equal(["Not good", "Look at this"], part.FindAll("a svg[role=img]").Select(sign => sign.GetAttribute("aria-label")));
    }
}
