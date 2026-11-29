using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialPlayerProfileQuery(MixEnum Mix, string Username, bool Supplemented = false)
    : IQuery<OfficialPlayerProfileRecord?>;
