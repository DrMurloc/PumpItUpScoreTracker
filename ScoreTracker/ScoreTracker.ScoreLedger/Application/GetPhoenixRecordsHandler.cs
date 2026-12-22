using MediatR;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class
    GetPhoenixRecordsHandler : IRequestHandler<GetPhoenixRecordsQuery, IEnumerable<RecordedPhoenixScore>>
{
    private readonly IScoreReader _scores;
    private readonly IUserAccessService _userAccess;

    public GetPhoenixRecordsHandler(IUserAccessService userAccess, IScoreReader scores)
    {
        _userAccess = userAccess;
        _scores = scores;
    }

    public async Task<IEnumerable<RecordedPhoenixScore>> Handle(GetPhoenixRecordsQuery request,
        CancellationToken cancellationToken)
    {
        return request.IncludeGhosts
            ? await _scores.GetBestScoresWithGhosts(request.Mix, request.UserId, cancellationToken)
            : await _scores.GetBestScores(request.Mix, request.UserId, cancellationToken);
    }
}