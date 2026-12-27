namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record LevelsInNumbers(string Name, IReadOnlyList<PlaysOfAKind> Kinds, string Sum, LineOfNumbers? CoOps) : GroupOfNumbers("levels", Name)
{
    private const double LevelAlone = .12;

    public LongestBar Longest { get; } = LongestBar.Among(Kinds.SelectMany(kind => kind.OnEachLevel.Values));

    public IReadOnlyList<int> Levels { get; } = Kinds.SelectMany(kind => kind.OnEachLevel.Keys).Distinct().OrderDescending().ToArray();

    protected override int Lines => Levels.Count + (CoOps == null ? 1 : 2);

    public override void TakeRoom(RoomForNumbers room)
    {
        var column = (1 - LevelAlone) / Kinds.Count;
        room.Take(LevelAlone + column, RoomForNumbers.WidthOfTheName(Name), RoomForNumbers.WidthOfASmallHeading(Kinds[0].Name) - RoomForNumbers.Between);
        foreach (var kind in Kinds.Skip(1)) room.Take(column, RoomForNumbers.WidthOfASmallHeading(kind.Name));
        room.Take(LevelAlone + column, RoomForNumbers.WidthOf(Sum), RoomForNumbers.WidthOf(Kinds[0].Together));
    }
}

public sealed record PlaysOfAKind(string Name, IReadOnlyDictionary<int, int> OnEachLevel, string Together);
