using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleRuns
{
    public static readonly IReadOnlyList<SmallBar> Calls = [.. new[] { 720, 540, 700, 720, 850, 660, 690, 700, 780, 620, 800, 930, 880, 890 }.Select(calls => new SmallBar(calls))];

    public static readonly IReadOnlyList<SmallBar> Deliveries = [new(5), new(3), new(4), new(5), new(10), new(9), new(6), new(4, 3), new(6), new(6), new(7), new(9), new(9), new(7)];

    public static readonly IReadOnlyList<SmallBar> Failing = [new(5), new(7), new(6), new(9), new(4), new(6), new(6), new(4), new(7), new(6), new(4), new(4), new(0, 6), new(0, 3)];

    public static readonly IReadOnlyList<SmallBar> ThreeDaysKnown = [.. Enumerable.Repeat(new SmallBar(0) { Unknown = true }, 11), new(41), new(36), new(12)];
}
