using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CreateDrawCommand(Guid? TournamentId, MixEnum Mix, IReadOnlyList<Guid> ChartIds,
        string? MatchName = null) : IRequest<DrawDto>
    {
    }
}
