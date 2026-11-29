using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialPlayerNamesQuery(MixEnum Mix, bool Supplemented = false)
    : IQuery<IReadOnlyList<string>>;
