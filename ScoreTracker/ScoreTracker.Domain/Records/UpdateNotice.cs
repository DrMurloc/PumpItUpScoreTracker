using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record UpdateNoticeTitle(int Id, string Title, string Version);

[ExcludeFromCodeCoverage]
public sealed record UpdateNotice(DateOnly? Day, IReadOnlyList<NoticeSong> Songs, int SongsPromised, IReadOnlyList<string> Unread)
{
    public IReadOnlyList<NoticeSong> RiseMix { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record NoticeSong(string Name)
{
    public string? Category { get; init; }

    public string? Artist { get; init; }

    public string? Bpm { get; init; }

    public IReadOnlyList<UpdateChart> Charts { get; init; } = [];

    public IReadOnlyList<string> Unread { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record UpdateChart(ChartType Type, int Level)
{
    public override string ToString() => Type == ChartType.CoOp ? $"CO-OP x{Level}" : $"{Type.GetShortHand()}{Level}";
}

[ExcludeFromCodeCoverage]
public sealed record OfficialBoard(string Id, string Song, Uri? Jacket, UpdateChart Chart);
