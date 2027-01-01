using System.Text.Json;
using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class HourTracksTests : ComponentTestBase
{
    private static readonly DateTimeOffset Six = new(2026, 12, 24, 6, 0, 0, TimeSpan.Zero);

    private static readonly TrackHour[] Hours = [new("6 to 7 AM", ["16 timeouts", "restarted 6:30 AM"]) { Tick = "6 AM" }, new("7 to 8 AM", ["nobody knows"]), new("8 to 9 AM", ["no timeouts"]) { Tick = "8 AM" }, new("9 to 10 AM", ["2 timeouts"])];

    [Fact]
    [Trait("Verifies", "STATLIB-005")]
    public void TheGraphsAndTheMarksStandOnOneScaleAndEveryHourComesWithItsWords()
    {
        var tracks = Tracks(new(Six.AddMinutes(30)) { Words = "6:30 AM" }, new(Six.AddHours(3)), new(Six.AddHours(4)));

        Assert.Equal(["--h:1", null, "--h:0", "--h:0.25"], tracks.FindAll("[data-kind=bars] i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal([false, true, false, false], tracks.FindAll("[data-kind=bars] i").Select(bar => bar.HasAttribute("data-unknown")));
        Assert.Equal(["--at:0.125", "--at:0.75"], tracks.FindAll("[data-kind=marks] i").Select(mark => mark.GetAttribute("style")));
        Assert.Equal(["--at:0", "--at:0.5"], tracks.FindAll("[data-kind=axis] small").Select(tick => tick.GetAttribute("style")));
        Assert.Equal(Hours.Select(hour => hour.Held.Prepend(hour.Name)), JsonSerializer.Deserialize<string[][]>(tracks.Find(".piu-hourtracks").GetAttribute("data-says")!)!);
    }

    [Fact]
    [Trait("Verifies", "STATLIB-005")]
    public void ForTheKeyboardAndAScreenReaderItIsOneSliderWithAStepForEachHour()
    {
        var slider = Tracks().Find("input");

        Assert.Equal(["range", "0", "3", "3", "How it’s doing", "Press an hour to read it."], new[] { "type", "min", "max", "value", "aria-label", "aria-valuetext" }.Select(slider.GetAttribute));
        Assert.Equal("true", Tracks().Find(".tracks").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void AMarkKeepsItsWordsOnlyWhereTheyHaveRoom()
    {
        var tracks = Tracks(Said(0, 30), Said(2, 0), Said(2, 10), Said(3, 50));

        Assert.Equal(["right", "left", "right", "left"], tracks.FindAll("[data-kind=marks] i").Select(mark => mark.QuerySelector("em")?.GetAttribute("data-side")));
        Assert.Equal([null, "right"], Tracks(Said(0, 5), Said(0, 20)).FindAll("[data-kind=marks] i").Select(mark => mark.QuerySelector("em")?.GetAttribute("data-side")));
    }

    private static HourMark Said(int hour, int minute) => new(Six.AddHours(hour).AddMinutes(minute)) { Words = "6:30 AM" };

    private IRenderedComponent<HourTracks> Tracks(params HourMark[] marks) => RenderComponent<HourTracks>(p => p.Add(t => t.Label, "How it’s doing").Add(t => t.From, Six).Add(t => t.Hours, Hours)
        .Add(t => t.Graphs, [new("Timeouts", [new(16) { Figure = "16" }, null, new(0), new(2)]) { Top = 8 }]).Add(t => t.Marks, [new("Restarts", IconName.Restart, marks)]));
}
