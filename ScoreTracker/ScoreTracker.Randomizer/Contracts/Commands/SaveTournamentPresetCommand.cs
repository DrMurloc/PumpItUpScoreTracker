using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record SaveTournamentPresetCommand(Guid TournamentId, Name Name, DrawPlan Plan, MixEnum Mix)
        : IRequest<bool>;
}
