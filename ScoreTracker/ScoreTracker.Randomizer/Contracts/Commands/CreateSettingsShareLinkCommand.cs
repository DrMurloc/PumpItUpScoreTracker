using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CreateSettingsShareLinkCommand(Name SettingsName) : IRequest<Guid>
    {
    }
}
