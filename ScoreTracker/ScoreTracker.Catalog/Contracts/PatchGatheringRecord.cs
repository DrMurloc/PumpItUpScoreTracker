namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record NewPatchRecord(PatchInBrief? LastIn, bool HasKey, PatchGatheringRecord? Gathering, PatchPlanRecord? Plan);

[ExcludeFromCodeCoverage]
public sealed record PatchInBrief(string Version, DateOnly? Day, int Songs, int Charts);

[ExcludeFromCodeCoverage]
public sealed record PatchGatheringRecord(DateTimeOffset BeganAt)
{
    public PatchStep Step { get; init; }

    public string? StoppedBy { get; init; }

    public NothingNewer? Nothing { get; init; }

    public NoticeInNumbers? Notice { get; init; }

    public VideosInNumbers? Videos { get; init; }

    public BoardsInNumbers? Boards { get; init; }

    public CatalogInNumbers? Catalog { get; init; }

    public int? Disagreements { get; init; }

    public bool IsOver => StoppedBy != null || Nothing != null || Disagreements != null;
}

[ExcludeFromCodeCoverage]
public sealed record NothingNewer(string Than, IReadOnlyList<string> WithoutSongs);

[ExcludeFromCodeCoverage]
public sealed record NoticeInNumbers(string Version, int Songs, int SongsWithCharts, int Charts);

[ExcludeFromCodeCoverage]
public sealed record VideosInNumbers(int Videos, int Charts, int ChartsWithOne);

[ExcludeFromCodeCoverage]
public sealed record BoardsInNumbers(int Jackets, int KoreanNames);

[ExcludeFromCodeCoverage]
public sealed record CatalogInNumbers(int New, int Joining, int InAlready, int Doubtful);

public enum PatchStep
{
    Notice,
    Videos,
    Boards,
    Catalog,
    Agreement
}
