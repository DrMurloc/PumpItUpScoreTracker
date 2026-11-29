using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialPumbilityBoardQuery(MixEnum Mix, string BoardName = PumbilityBoards.Combined)
    : IQuery<OfficialPumbilityBoard?>;
