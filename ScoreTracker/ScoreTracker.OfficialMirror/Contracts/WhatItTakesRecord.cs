namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record WhatItTakesRecord(
    DateTimeOffset? SnapshotAt,
    bool BoardFull,
    int BoardCount,
    CutlineTierRecord? Entry,
    IReadOnlyList<CutlineTierRecord> Tiers,
    IReadOnlyList<BoardCutlineRecord> Boards,
    IReadOnlyList<CutlineHistoryPointRecord> History);

[ExcludeFromCodeCoverage]
public sealed record CutlineTierRecord(int Rank, decimal Value, decimal? WeekDelta, int? LevelForAAA,
    int? LevelForS, int? LevelForSS, int? LevelForSSS);

[ExcludeFromCodeCoverage]
public sealed record BoardCutlineRecord(string Type, decimal? EntryValue, decimal? WeekDelta, bool BoardFull);

[ExcludeFromCodeCoverage]
public sealed record CutlineHistoryPointRecord(DateTimeOffset At, decimal Value, int? LevelForAAA,
    int? LevelForS, int? LevelForSS, int? LevelForSSS);
