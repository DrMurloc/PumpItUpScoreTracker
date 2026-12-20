using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLinkedOfficialPlayerTagsQuery(MixEnum Mix, IReadOnlyCollection<Guid> UserIds)
    : IQuery<IReadOnlyDictionary<Guid, string>>;
