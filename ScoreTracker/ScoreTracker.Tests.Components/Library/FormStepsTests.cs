using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Examples.FormSteps;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FormStepsTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "WIRE-004")]
    public async Task AStepSaysWhereItStandsFromWhatIsTypedAndNoneIsLocked()
    {
        this.RenderInteractive();
        var form = RenderComponent<AListing>();
        Assert.Equal(["done", "open", "optional", "waiting"], States(form));
        Assert.Empty(form.FindAll("input:disabled, textarea:disabled"));

        await form.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "One page a folder." });
        form.WaitForAssertion(() => Assert.Equal(["done", "changed", "optional", "waiting"], States(form)));

        await form.Find(".foot button").ClickAsync(new());
        form.WaitForAssertion(() => Assert.Equal(["done", "done", "optional", "waiting"], States(form)));
    }

    private static IEnumerable<string?> States(IRenderedFragment form) => form.FindAll("ol.piu-formsteps > li.piu-formstep").Select(step => step.GetAttribute("data-state"));
}
