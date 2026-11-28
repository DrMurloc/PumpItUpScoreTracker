using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RedrawCardsCommand(Guid DrawId, MixEnum Mix, IReadOnlyList<Guid> ChartIds)
        : IRequest<DrawDto>
    {
    }
}
