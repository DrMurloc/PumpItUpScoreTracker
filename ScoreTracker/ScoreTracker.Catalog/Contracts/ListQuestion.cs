using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public abstract record ListQuestion(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId)
{
    public string? Text { get; init; }

    public string? Filter { get; init; }

    public IReadOnlyCollection<MixEnum>? FilterIsFrom { get; init; }

    public bool IsTurnedRound { get; init; }

    public int? Page { get; init; } = 1;

    public int PageSize { get; init; } = 24;
}
