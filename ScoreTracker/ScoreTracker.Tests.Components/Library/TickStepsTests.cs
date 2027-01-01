using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TickStepsTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "STATLIB-007")]
    public void TheSecondOfSixRunsAfterATickWithWhatTheFirstFoundAndFourWait()
    {
        var steps = Steps(new("Read the note", TickState.Done) { Note = "12 boxes" }, new("Find a shelf", TickState.Running) { Note = "not known yet" }, new("Look up prices"), new("Compare"), new("Print"), new("Show them"));

        Assert.Equal(["Done Read the note 12 boxes", "Running Find a shelf", "Waiting Look up prices", "Waiting Compare", "Waiting Print", "Waiting Show them"], steps);
    }

    [Fact]
    [Trait("Verifies", "STATLIB-007")]
    [Trait("Verifies", "STATLIB-001")]
    public void AStepThatFailedSaysWhyAndTheOnesAfterItStillWait()
    {
        var steps = Steps(new("Read the note", TickState.Done), new("Find a shelf", TickState.Failed) { Note = "The cellar is full." }, new("Look up prices"));

        Assert.Equal(["Done Read the note", "Failed Find a shelf The cellar is full.", "Waiting Look up prices"], steps);
    }

    [Fact]
    [Trait("Verifies", "STATLIB-007")]
    public void TheOneThatRunsTurnsAndIsTheCurrentStep()
    {
        var steps = RenderComponent<TickSteps>(p => p.Add(s => s.Label, "Bring it in").Add(s => s.Steps, [new("One", TickState.Running), new("Two")]));

        Assert.NotNull(steps.Find("[aria-current=step] .piu-pad"));
        Assert.Single(steps.FindAll(".piu-pad"));
        Assert.Equal("polite", steps.Find("ol").GetAttribute("aria-live"));
    }

    private string[] Steps(params TickStep[] steps) => RenderComponent<TickSteps>(p => p.Add(s => s.Label, "Bring it in").Add(s => s.Steps, steps))
        .FindAll("li").Select(step => string.Join(' ', new[] { step.QuerySelector("svg[aria-label]")?.GetAttribute("aria-label") ?? step.QuerySelector(".piu-hide")!.TextContent, step.QuerySelector("b")!.TextContent, step.QuerySelector("small")?.TextContent }.Where(words => words != null))).ToArray();
}
