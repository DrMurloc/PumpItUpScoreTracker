using System.Text.Json.Serialization;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PatchPlanRecord(string Version, DateOnly? Day, IReadOnlyList<PatchSongRecord> Songs, IReadOnlyList<PatchDisagreement> Loose)
{
    public IEnumerable<PatchSongRecord> ToBringIn => Songs.Where(song => song.Standing != PatchStanding.IsIn);

    public int Disagreements => Loose.Count + ToBringIn.Sum(song => song.Disagreements.Count);
}

[ExcludeFromCodeCoverage]
public sealed record PatchSongRecord(string Name, PatchStanding Standing, IReadOnlyList<PatchChartRecord> Charts, IReadOnlyList<PatchDisagreement> Disagreements)
{
    public string? KoreanName { get; init; }

    public string? Artist { get; init; }

    public string? Category { get; init; }

    public Channel? Channel { get; init; }

    public Bpm? Bpm { get; init; }

    public SongType? Type { get; init; }

    public TimeSpan? Length { get; init; }

    public Uri? Jacket { get; init; }

    public Guid? SongId { get; init; }

    public string? ArtistInTheNotice { get; init; }

    public IReadOnlyList<int>? HalfDoubles { get; init; }

    public IReadOnlyList<PatchSettlement> Settled { get; init; } = [];

    public bool KeepsPiuGamesJacket { get; init; }

    [JsonIgnore] public bool IsAdded { get; init; }

    [JsonIgnore] public bool IsOfRiseMix => HalfDoubles != null;

    [JsonIgnore] public bool IsReady => Standing is not (PatchStanding.IsIn or PatchStanding.Doubtful) && Disagreements.Count == 0;
}

[ExcludeFromCodeCoverage]
public sealed record PatchChartRecord(UpdateChart Chart, string? VideoId, string? StepArtist, Guid? Joins)
{
    public string? VideoChannel { get; init; }

    public bool IsThere { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PatchQuestion(string Key, PatchDisagreement About, IReadOnlyList<string>? Choices, bool MayStayEmpty = false);

[ExcludeFromCodeCoverage]
public sealed record PatchSettlement(PatchQuestion Question, string Choice, string? Reason)
{
    public PatchVideoRecord? Video { get; init; }
}

public enum PatchStanding
{
    New,
    Joins,
    IsIn,
    Doubtful,
    IsPartlyIn,
    OfRiseMix
}
