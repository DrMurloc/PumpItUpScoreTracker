using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record ResolveOfficialPlayersQuery(MixEnum Mix, IReadOnlyCollection<string> Tags)
    : IQuery<IReadOnlyList<OfficialPlayerResolution>>;
