using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class AskBarTests : ComponentTestBase
{
    private int _putOff;

    [Fact]
    [Trait("Verifies", "LIB-031")]
    public async Task OneThatCanWaitHasNotNowAndThePageHearsOfIt()
    {
        var bar = Draw(canWait: true);

        await bar.Find("[aria-label='Not now']").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, _putOff);
        Assert.Equal("Where in the United States? Pick your state.", bar.Find("p").TextContent);
        Assert.Equal("Where in the United States?", bar.Find("p > b").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-031")]
    public void OneThatCannotWaitHasOnlyTheButtonThatAnswersIt()
    {
        Assert.Equal(["Set your state"], Draw(canWait: false).FindAll("button").Select(button => button.TextContent));
    }

    private IRenderedComponent<AskBar> Draw(bool canWait) => RenderComponent<AskBar>(p => p.Add(b => b.Title, "Where in the United States?").Add(b => b.CanWait, canWait).AddChildContent("Pick your state.")
        .Add<Button>(b => b.Action, button => button.AddChildContent("Set your state")).Add(b => b.OnNotNow, () => _putOff++));
}
