using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSupplementedSummaryQuery(MixEnum Mix) : IQuery<SupplementedSummaryRecord>;
