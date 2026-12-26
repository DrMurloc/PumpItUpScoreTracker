namespace ScoreTracker.Recaps.Contracts;

public sealed record RecapShared(int Players)
{
    public int PlayersOnPhoenix2 { get; init; }

    public int PlayersOnRise { get; init; }

    public IReadOnlyDictionary<PlayerType2026, int> PlayersOfEachType { get; init; } = new Dictionary<PlayerType2026, int>();

    public IReadOnlyDictionary<KindOfYear2026, int> PlayersOfEachKind { get; init; } = new Dictionary<KindOfYear2026, int>();

    public IReadOnlyDictionary<Badge2026, int> BadgeHolders { get; init; } = new Dictionary<Badge2026, int>();

    public IReadOnlyDictionary<Achievement2026, int> AchievementHolders { get; init; } =
        new Dictionary<Achievement2026, int>();

    public IReadOnlyDictionary<int, int> CoOpsByPlayers { get; init; } = new Dictionary<int, int>();

    public IReadOnlyList<int> CoOpTitleHolders { get; init; } = Array.Empty<int>();

    public UsualImport? UsualImport { get; init; }

    public GroupBoards<string> Flags { get; init; } =
        new(0, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<string>>>());

    public GroupBoards<Guid> Communities { get; init; } =
        new(0, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<Guid>>>());

    public int CoOps()
    {
        return CoOpsByPlayers.Values.Sum();
    }
}

[ExcludeFromCodeCoverage]
public sealed record UsualImport(int Plays, int PassedCharts, int Titles);
