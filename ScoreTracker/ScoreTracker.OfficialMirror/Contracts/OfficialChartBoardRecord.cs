namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialChartBoardRecord(DateTimeOffset AsOf,
    IReadOnlyList<OfficialChartBoardEntryRecord> Entries);

[ExcludeFromCodeCoverage]
public sealed record OfficialChartBoardEntryRecord(int Place, OfficialPlayerRecord Player, int Score,
    bool IsSupplemented = false);
