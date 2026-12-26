using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ReconnectCardTests : ComponentTestBase
{
    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData("trying", "Reconnecting…", new string[0])]
    [InlineData("paused", "Session paused.", new[] { "Resume" })]
    [InlineData("failed", "Couldn’t reconnect.", new[] { "Try again" })]
    [InlineData("ended", "Your session ended.", new[] { "Reload the page", "Copy what you typed" })]
    [InlineData("crashed", "Something broke on this page", new[] { "Reload the page", "Copy what you typed" })]
    [InlineData("back", "Connected again", new string[0])]
    public void WhatItSaysIsInThePageFromTheStartBecauseNobodyCanBeAskedLater(string state, string says, string[] waysOn)
    {
        var words = RenderComponent<ReconnectCard>().Find($".piu-reconnect > [data-line-on={state}]");

        Assert.Equal(says, words.QuerySelector("b")!.TextContent);
        Assert.Equal(waysOn, words.QuerySelectorAll("button").Select(button => button.TextContent));
    }

    [Fact]
    public void BlazorFindsItInPlaceOfItsOwnCoverAndCountsItsTriesInIt()
    {
        var card = RenderComponent<ReconnectCard>();

        Assert.True(card.Find("#components-reconnect-modal").Matches("div.piu-reconnect[role=status][popover=manual]"));
        Assert.Equal("Attempt  of ", card.Find(".tries").TextContent);
        Assert.Equal(["components-reconnect-current-attempt", "components-reconnect-max-retries"], card.FindAll(".tries > span").Select(number => number.Id));
        Assert.Single(card.FindAll("#blazor-error-ui"));
    }

    [Fact]
    public void WhatAWaitingMainButtonSaysStandsBesideIt()
    {
        Assert.Matches("<template data-waiting><svg .*Waiting for the connection</span></template>", RenderComponent<ReconnectCard>().Markup);
    }

    [Fact]
    public void ItHasNoSettings()
    {
        Assert.Empty(Settings.PropertiesOf(typeof(ReconnectCard)));
    }
}
