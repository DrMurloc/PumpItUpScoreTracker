using MediatR;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record ImportOfficialPlayerScoresCommand(string Username, RedactedString Password, string? GameTag,
        bool IncludeBroken, MixEnum Mix = MixEnum.Phoenix) : IRequest<OfficialImportResult>;
}
