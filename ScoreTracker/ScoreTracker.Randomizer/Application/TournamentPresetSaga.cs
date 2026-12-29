using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Domain;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class TournamentPresetSaga(IRandomizerRepository presets, IMediator mediator,
        ICurrentUserAccessor currentUser) :
        IRequestHandler<AddTournamentPresetCommand>,
        IRequestHandler<SaveTournamentPresetCommand, bool>,
        IRequestHandler<RenameTournamentPresetCommand, bool>
    {
        private readonly Staff _staff = new(mediator, currentUser);

        public async Task Handle(AddTournamentPresetCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanManage(request.TournamentId, cancellationToken);
            await presets.AddTournamentPreset(request.TournamentId, Typed.AsAPreset(request.Name), request.Mix, request.Plan,
                cancellationToken);
        }

        public async Task<bool> Handle(SaveTournamentPresetCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanManage(request.TournamentId, cancellationToken);
            return await presets.SaveTournamentPreset(request.TournamentId, Typed.AsAPreset(request.Name), request.Plan,
                request.Mix, cancellationToken);
        }

        public async Task<bool> Handle(RenameTournamentPresetCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanManage(request.TournamentId, cancellationToken);
            return await presets.RenameTournamentPreset(request.TournamentId, request.Name, Typed.AsAPreset(request.NewName),
                cancellationToken);
        }

        private Task EnsureCanManage(Guid tournamentId, CancellationToken cancellationToken)
        {
            return _staff.EnsureOrganizer(tournamentId, "manage this tournament's randomizer settings",
                cancellationToken);
        }
    }
}
