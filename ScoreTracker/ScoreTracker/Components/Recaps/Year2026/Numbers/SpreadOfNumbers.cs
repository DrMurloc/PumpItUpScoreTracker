namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record SpreadOfNumbers(string Id, string Name, string Says, IReadOnlyList<(string Name, int Count)> All) : GroupOfNumbers(Id, Name)
{
    private const double NameAlone = .4;
    private const double GapAfterAName = .2;

    public LongestBar Longest { get; } = LongestBar.Among(All.Select(line => line.Count));

    protected override int Lines => All.Count;

    public override void TakeRoom(RoomForNumbers room)
    {
        room.Take(1, RoomForNumbers.WidthOfTheName(Name), RoomForNumbers.WidthOfASmallHeading(Says));
        foreach (var (name, _) in All) room.Take(NameAlone, RoomForNumbers.WidthOf(name) - GapAfterAName);
    }
}
