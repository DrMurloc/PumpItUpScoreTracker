using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record SubmitQualifierScoreCommand(
        Guid TournamentId,
        Name UserName,
        Guid ChartId,
        Uri PhotoUrl,
        PhoenixScore? Score = null,
        XxJudgements? Judgements = null) : IRequest
    {
    }
}
