using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Examples.TitleLadder;
using ScoreTracker.Tests.Components.Library;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class TitleDialogTests : ComponentTestBase
{
    [Theory]
    [InlineData(1, 9, "EXPERT")]
    [InlineData(0, 1, "LV.1")]
    public async Task TheStepsOfALadderCanBeWalkedToTheirEnds(int way, int from, string to)
    {
        this.RenderInteractive();
        var page = RenderComponent<Skill>();
        await page.FindAll(".piu-ladder .step")[from].ClickAsync(new MouseEventArgs());

        await page.FindAll(".pg-turn")[way].QuerySelector("button")!.ClickAsync(new MouseEventArgs());

        Assert.EndsWith(to, page.Find("dialog h2").TextContent);
        Assert.Null(page.FindAll(".pg-turn")[way].QuerySelector("button"));
    }
}
