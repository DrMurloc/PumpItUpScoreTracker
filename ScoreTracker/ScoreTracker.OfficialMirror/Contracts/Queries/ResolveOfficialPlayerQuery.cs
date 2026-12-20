using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record ResolveOfficialPlayerQuery(MixEnum Mix, string Tag)
    : IQuery<OfficialPlayerResolution?>;
