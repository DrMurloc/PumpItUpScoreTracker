using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface IMaxComboRepository
{
    IAsyncEnumerable<MissingMaxCombo> GetMissing(CancellationToken cancellationToken);
    Task Fill(MissingMaxCombo missing, int maxCombo, CancellationToken cancellationToken);
}

internal sealed record MissingMaxCombo(Guid Id, bool IsRecord, Guid UserId, MixEnum Mix, Guid ChartId,
    JudgementCounts Judgements, PhoenixScore Score, bool IsBroken);
