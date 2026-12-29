using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RenameTournamentPresetCommand(Guid TournamentId, Name Name, Name NewName) : IRequest<bool>;
}
