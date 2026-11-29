using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record DrawDto(Guid Id, Guid Slug, MixEnum Mix, Guid? TournamentId,
        IReadOnlyList<DrawCardDto> Cards, string? Name = null)
    {
    }

    [ExcludeFromCodeCoverage]
    public sealed record DrawCardDto(Guid PullId, Guid ChartId, int Order, DrawCardState State)
    {
    }
}
