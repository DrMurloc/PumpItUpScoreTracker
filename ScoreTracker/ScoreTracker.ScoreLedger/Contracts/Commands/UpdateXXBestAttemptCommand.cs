using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record UpdateXXBestAttemptCommand(Guid chartId,
    XXLetterGrade? LetterGrade, bool IsBroken, XXScore? Score, MixEnum Mix = MixEnum.XX,
    bool KeepBestStats = false,
    string Source = ScoreJournalEntry.ManualSource) : IRequest
{
}
