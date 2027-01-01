namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record NewPatchRecord(PatchInBrief? LastIn, bool HasKey, PatchGatheringRecord? Gathering, PatchPlanRecord? Plan)
{
    public PatchFoundRecord? Found { get; init; }

    public IReadOnlyList<WaitingSongRecord> Waiting { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record PatchFoundRecord(string Version, DateOnly? Day, int Songs);

[ExcludeFromCodeCoverage]
public sealed record WaitingSongRecord(string Version, PatchSongRecord Song, IReadOnlyList<PatchQuestion> Questions);

[ExcludeFromCodeCoverage]
public sealed record PatchInBrief(string Version, DateOnly? Day, int Songs, int Charts);

[ExcludeFromCodeCoverage]
public sealed record PatchGatheringRecord(DateTimeOffset BeganAt)
{
    public string? Version { get; init; }

    public PatchStep Step { get; init; }

    public string? StoppedBy { get; init; }

    public NothingNewer? Nothing { get; init; }

    public NoticeInNumbers? Notice { get; init; }

    public VideosInNumbers? Videos { get; init; }

    public BoardsInNumbers? Boards { get; init; }

    public CatalogInNumbers? Catalog { get; init; }

    public SettledInNumbers? Settled { get; init; }

    public AddedInNumbers? Added { get; init; }

    public bool IsOver => StoppedBy != null || Nothing != null || Added != null;
}

[ExcludeFromCodeCoverage]
public sealed record NothingNewer(string Than, IReadOnlyList<string> WithoutSongs);

[ExcludeFromCodeCoverage]
public sealed record NoticeInNumbers(string Version, int Songs, int SongsWithCharts, int Charts)
{
    public int RiseMix { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record VideosInNumbers(int Videos, int Charts, int ChartsWithOne);

[ExcludeFromCodeCoverage]
public sealed record BoardsInNumbers(int Jackets, int KoreanNames);

[ExcludeFromCodeCoverage]
public sealed record CatalogInNumbers(int New, int Joining, int InAlready, int Doubtful)
{
    public int PartlyIn { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record SettledInNumbers(int Settled, int Left);

[ExcludeFromCodeCoverage]
public sealed record AddedInNumbers(int Songs, int Charts, int HalfDoubles, int Waiting);

public enum PatchStep
{
    Notice,
    Videos,
    Boards,
    Catalog,
    Agreement,
    Adding
}
