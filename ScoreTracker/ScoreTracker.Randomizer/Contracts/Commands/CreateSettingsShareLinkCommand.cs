using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CreateSettingsShareLinkCommand(Name SettingsName, MixEnum Mix, Guid? IdOfAFirstOne = null)
        : IRequest<Guid>
    {
    }
}
