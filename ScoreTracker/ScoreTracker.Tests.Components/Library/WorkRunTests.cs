using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class WorkRunTests : ComponentTestBase
{
    private static readonly DateTimeOffset Began = new(2026, 12, 24, 14, 56, 30, TimeSpan.Zero);

    [Theory]
    [Trait("Verifies", "STATLIB-006")]
    [InlineData(false)]
    [InlineData(true)]
    public void WhileItRunsItHasAClockForTheBrowserBesideHowLongItUsuallyTakes(bool inAList)
    {
        var run = Run(WorkState.Running, inAList: inAList);

        Assert.Equal("Running,  · usually 10 to 25 min", run.Find("[role=status]").TextContent);
        Assert.Equal($"{Began.ToUnixTimeMilliseconds()}", run.Find("[role=status] [role=timer]").GetAttribute("data-since"));
        Assert.NotEmpty(run.FindAll(".piu-pad"));
        Assert.Empty(run.FindAll(".piu-iconbtn"));
    }

    [Theory]
    [Trait("Verifies", "STATLIB-006")]
    [Trait("Verifies", "STATLIB-001")]
    [InlineData(WorkState.Crashed, 30, "alert", "Crashed 9:57 AM, after 30 s", "broken")]
    [InlineData(WorkState.Finished, 0, "status", "Finished 9:57 AM, after 1 s", "fine")]
    [InlineData(WorkState.Finished, 790, "status", "Finished 9:57 AM, after 13 min", "fine")]
    [InlineData(WorkState.Finished, 7500, "status", "Finished 9:57 AM, after 2 h 5 min", "fine")]
    public void OnceItIsOverItSaysWhenAndAfterHowLongAndACrashIsToldAtOnce(WorkState state, int seconds, string role, string says, string sign)
    {
        var run = Run(state, seconds);

        Assert.Equal(says, run.Find($"[role={role}]").TextContent);
        Assert.Empty(run.FindAll("[role=timer]"));
        Assert.Equal(sign, run.Find(".sign").GetAttribute("data-condition"));
    }

    [Fact]
    public async Task OnceItIsOverItCanBeHidden()
    {
        var hidden = 0;
        var run = RenderComponent<WorkRun>(p => p.Add(r => r.State, WorkState.Finished).Add(r => r.OnHide, () => hidden++));

        await run.Find("[aria-label='Hide this']").ClickAsync(new());

        Assert.Equal(1, hidden);
    }

    private IRenderedComponent<WorkRun> Run(WorkState state, int seconds = 0, bool inAList = false) => RenderComponent<WorkRun>(p => p.Add(r => r.State, state).Add(r => r.Started, Began).Add(r => r.Usually, "10 to 25 min").Add(r => r.Took, TimeSpan.FromSeconds(seconds)).Add(r => r.InAList, inAList).Add(r => r.Title, inAList ? "Backfill" : null).Add(r => r.When, "9:57 AM"));
}
