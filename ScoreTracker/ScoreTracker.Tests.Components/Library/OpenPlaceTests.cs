using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class OpenPlaceTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "GAMELIB-021")]
    public void ItSaysThatFirstPlaceIsOpenWithTheOneThingToDoAboutIt()
    {
        var place = RenderComponent<OpenPlace>(p => p.Add(o => o.Title, "First place is open").Add(o => o.Actions, "<button>Record</button>"));

        Assert.Equal(("1", "First place is open", "Record"), (place.Find(".place").TextContent, place.Find("b").TextContent, place.Find(".acts > button").TextContent));
        Assert.Single(place.FindAll(".ring"));
        Assert.Empty(place.FindAll("p, .piu-notice, [role=alert]"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-021")]
    public void OfAGroupItSaysWhichOneHasNobodyOnIt()
    {
        var place = RenderComponent<OpenPlace>(p => p.Add(o => o.Title, "Night Owls: nobody yet").Add(o => o.ChildContent, "Everyone: 3 players"));

        Assert.Equal(("Night Owls: nobody yet", "Everyone: 3 players"), (place.Find("b").TextContent, place.Find("p").TextContent));
        Assert.Empty(place.FindAll(".acts"));
    }
}
