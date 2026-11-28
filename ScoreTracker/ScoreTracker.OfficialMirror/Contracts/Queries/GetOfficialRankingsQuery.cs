using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialRankingsQuery(MixEnum Mix, string Type = "All", bool Supplemented = false)
    : IQuery<OfficialRankingsRecord>;
