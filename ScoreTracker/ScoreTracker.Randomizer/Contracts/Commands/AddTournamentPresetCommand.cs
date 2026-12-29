using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record AddTournamentPresetCommand(Guid TournamentId, Name Name, MixEnum Mix, DrawPlan? Plan = null)
        : IRequest;
}
