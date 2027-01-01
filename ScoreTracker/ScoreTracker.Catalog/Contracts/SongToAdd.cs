using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SongToAdd(Name Name, Name KoreanName, Name Artist, SongType Type, Bpm Bpm, TimeSpan Length, Uri Jacket, IReadOnlyList<ChartToAdd> Charts)
{
    public Channel? Channel { get; init; }

    public Guid? Joins { get; init; }

    public bool IsPartlyIn { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record ChartToAdd(ChartType Type, DifficultyLevel Level)
{
    public Name? StepArtist { get; init; }

    public VideoToAdd? Video { get; init; }

    public Guid? Joins { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record VideoToAdd(Uri Address, Name Channel);

[ExcludeFromCodeCoverage]
public sealed record SongAdded(Guid Id, bool HasItsJacketHere);
