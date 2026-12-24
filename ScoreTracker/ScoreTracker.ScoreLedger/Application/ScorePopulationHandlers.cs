using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetScorePopulationHandler(IScorePopulationRepository repository)
    : IRequestHandler<GetScorePopulationQuery, IReadOnlyList<LevelScorePopulation>?>
{
    public async Task<IReadOnlyList<LevelScorePopulation>?> Handle(GetScorePopulationQuery request,
        CancellationToken cancellationToken)
    {
        return (await repository.GetLastMeasured(request.Mix, cancellationToken))?.Population;
    }
}

internal sealed class GetJudgementSpreadsHandler(IScorePopulationRepository repository)
    : IRequestHandler<GetJudgementSpreadsQuery, IReadOnlyList<GradeJudgementSpread>?>
{
    public async Task<IReadOnlyList<GradeJudgementSpread>?> Handle(GetJudgementSpreadsQuery request,
        CancellationToken cancellationToken)
    {
        return (await repository.GetLastMeasured(request.Mix, cancellationToken))?.Spreads;
    }
}

internal sealed class GetJudgedPlaysHandler(IScoreJournalRepository journal)
    : IRequestHandler<GetJudgedPlaysQuery, IReadOnlyList<ScoreJournalEntry>>
{
    public async Task<IReadOnlyList<ScoreJournalEntry>> Handle(GetJudgedPlaysQuery request,
        CancellationToken cancellationToken)
    {
        return await journal.GetJudgedPlays(request.UserId, request.Mix,
            Math.Clamp(request.Limit, 1, 500), cancellationToken);
    }
}
