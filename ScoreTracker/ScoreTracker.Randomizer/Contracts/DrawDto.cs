using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record DrawDto(Guid Id, Guid Slug, MixEnum Mix, Guid? TournamentId,
        IReadOnlyList<DrawCardDto> Cards, string? Name = null, DrawPlan? Plan = null, string? WhosPlaying = null,
        DateTimeOffset? DoneAt = null, DateTimeOffset CreatedAt = default, DateTimeOffset UpdatedAt = default)
    {
    }

    [ExcludeFromCodeCoverage]
    public sealed record DrawCardDto(Guid PullId, Guid ChartId, int Order, DrawCardState State, int? Bucket = null,
        bool IsKept = false)
    {
    }
}
