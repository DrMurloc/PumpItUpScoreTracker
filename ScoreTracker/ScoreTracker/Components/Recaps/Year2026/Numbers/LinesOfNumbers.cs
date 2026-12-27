using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record LinesOfNumbers(string Id, string Name, string Says, IReadOnlyList<LineOfNumbers> All) : GroupOfNumbers(Id, Name)
{
    private const double LettersOfAColumn = 16.4;
    private const double Left = .4;
    private const double Right = .54;

    public IReadOnlyList<LineOfNumbers> OnTheLeft { get; init; } = [];

    public IReadOnlyList<LineOfNumbers> OnTheRight { get; init; } = [];

    public bool StandSideBySide => FitIn(Left, OnTheLeft) && FitIn(Right, OnTheRight);

    protected override int Lines => All.Sum(line => line.Height)
        + (StandSideBySide ? Math.Max(OnTheLeft.Count, OnTheRight.Count) : OnTheLeft.Count + OnTheRight.Count);

    public override void TakeRoom(RoomForNumbers room)
    {
        foreach (var line in StandSideBySide ? All : OnTheLeft.Concat(OnTheRight).Concat(All))
            room.Take(1, RoomForNumbers.WidthOf(line.Name), RoomForNumbers.WidthOf(line.Number));
        if (Says.Length > 0) room.Take(1, RoomForNumbers.WidthOfTheName(Name), RoomForNumbers.WidthOfASmallHeading(Says));
    }

    private static bool FitIn(double share, IEnumerable<LineOfNumbers> lines)
    {
        return lines.All(line =>
            RoomForNumbers.WidthOf(line.Name) + RoomForNumbers.WidthOf(line.Number) + RoomForNumbers.Between <= LettersOfAColumn * share);
    }
}

public sealed record LineOfNumbers(string Name, string Number)
{
    public LineOfNumbers(string name, HoursAndMinutes time) : this(name, time.Plain)
    {
        Time = time;
    }

    public HoursAndMinutes? Time { get; }

    public Sentence? About { get; init; }

    public int Height => About == null ? 1 : 2;
}
