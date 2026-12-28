using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Domain;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class PresetSaga(IRandomizerRepository presets, ICurrentUserAccessor currentUser) :
        IRequestHandler<SavePresetCommand, bool>,
        IRequestHandler<CopyPresetCommand, bool>
    {
        private Guid Player => currentUser.IsLoggedIn ? currentUser.User.Id : throw new UserNotLoggedInException();

        public async Task<bool> Handle(SavePresetCommand request, CancellationToken cancellationToken)
        {
            return await presets.SavePreset(Player, Typed.AsAPreset(request.Name), request.Plan, request.Mix,
                cancellationToken);
        }

        public async Task<bool> Handle(CopyPresetCommand request, CancellationToken cancellationToken)
        {
            return await presets.CopyPreset(Player, request.LinkId, cancellationToken);
        }
    }
}
