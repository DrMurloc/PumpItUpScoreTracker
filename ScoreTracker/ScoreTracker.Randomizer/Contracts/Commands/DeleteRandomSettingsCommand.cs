using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteRandomSettingsCommand(Name SettingsName, MixEnum Mix) : IRequest
    {
    }
}
