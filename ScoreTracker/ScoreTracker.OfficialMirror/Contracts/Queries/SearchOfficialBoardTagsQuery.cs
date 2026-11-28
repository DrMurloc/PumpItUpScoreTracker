using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record SearchOfficialBoardTagsQuery(MixEnum Mix, string Term, int Take = 10)
    : IQuery<IReadOnlyList<OfficialPlayerRecord>>;
