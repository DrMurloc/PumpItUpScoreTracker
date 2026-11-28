using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPiuGameAccountIdentityQuery(string Username, RedactedString Password,
        MixEnum Mix = MixEnum.Phoenix)
    : IQuery<PiuGameAccountIdentity>
{
}
