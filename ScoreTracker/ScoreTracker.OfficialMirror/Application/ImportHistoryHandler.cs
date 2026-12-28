using MediatR;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class ImportHistoryHandler
    : IRequestHandler<GetImportHistoryQuery, IReadOnlyList<ImportAttemptRecord>>,
        IRequestHandler<GetLastImportQuery, ImportAttemptRecord?>
{
    private readonly IImportResultRepository _results;

    public ImportHistoryHandler(IImportResultRepository results)
    {
        _results = results;
    }

    public Task<IReadOnlyList<ImportAttemptRecord>> Handle(GetImportHistoryQuery request,
        CancellationToken cancellationToken)
    {
        return _results.GetRecent(request.UserId, request.Take, cancellationToken);
    }

    public Task<ImportAttemptRecord?> Handle(GetLastImportQuery request, CancellationToken cancellationToken)
    {
        return _results.GetLast(request.UserId, request.Mix, cancellationToken);
    }
}
