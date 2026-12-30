using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CommentRulesTests : ComponentTestBase
{
    private const string Read = "I've read these, and I'll keep it fun.";
    private const string Private = "My profile is private. I understand my username, avatar, and country will be visible on public comments.";

    public CommentRulesTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(CommentNeeds.Rules, 4, Read)]
    [InlineData(CommentNeeds.Private, 0, Private)]
    [InlineData(CommentNeeds.Rules | CommentNeeds.Private, 4, Read, Private)]
    public async Task ItAsksForWhatIsLeftToAgreeToAndContinueWaitsForEveryTick(CommentNeeds needs, int rules, params string[] ticks)
    {
        var agreed = new List<CommentNeeds>();
        var card = RenderComponent<CommentRules>(p => p.Add(c => c.Needs, needs).Add(c => c.OnAgree, what => agreed.Add(what)));
        Assert.Equal(rules, card.FindAll("li").Count);
        Assert.Equal(ticks, card.FindAll(".ticks label").Select(tick => tick.TextContent.Trim()));

        for (var at = 0; at < ticks.Length; at++)
        {
            Assert.True(card.Find("[type=submit]").HasAttribute("disabled"));
            await card.Find("form").SubmitAsync();
            await card.FindAll(".ticks input")[at].ChangeAsync(new ChangeEventArgs { Value = true });
        }

        Assert.Empty(agreed);
        Assert.False(card.Find("[type=submit]").HasAttribute("disabled"));
        await card.Find("form").SubmitAsync();
        Assert.Equal([needs], agreed);
    }

    [Fact]
    public async Task WhenItIsNotSavedTheTickStaysAndItSaysSo()
    {
        var card = RenderComponent<CommentRules>(p => p.Add(c => c.OnAgree, _ => throw new TimeoutException()));
        await card.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

        await card.Find("form").SubmitAsync();

        Assert.Equal("That didn’t save.", card.Find("[role=alert]").TextContent);
        Assert.True(card.Find("input").HasAttribute("data-on"));
        Assert.False(card.Find("[type=submit]").HasAttribute("disabled"));
    }
}
