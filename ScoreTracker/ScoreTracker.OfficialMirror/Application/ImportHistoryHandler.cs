using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class ImportHistoryHandler
    : IRequestHandler<GetImportHistoryQuery, IReadOnlyList<ImportAttemptRecord>>,
        IRequestHandler<GetLastImportQuery, ImportAttemptRecord?>,
        IRequestHandler<GetImportDaysQuery, IReadOnlyList<ImportDayRecord>>
{
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly IImportResultRepository _results;

    public ImportHistoryHandler(IImportResultRepository results, IDateTimeOffsetAccessor clock)
    {
        _results = results;
        _clock = clock;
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

    public async Task<IReadOnlyList<ImportDayRecord>> Handle(GetImportDaysQuery request, CancellationToken cancellationToken)
    {
        var first = DateOnly.FromDateTime(_clock.Now.UtcDateTime).AddDays(1 - request.Days);
        var counts = (await _results.CountByDay(first, cancellationToken)).ToLookup(each => each.Day);
        return Enumerable.Range(0, request.Days).Select(first.AddDays).Select(day =>
        {
            int Of(params ImportOutcome[] outcomes) => counts[day].Where(each => outcomes.Contains(each.Outcome)).Sum(each => each.Count);
            return new ImportDayRecord(day, Of(ImportOutcome.Completed), Of(ImportOutcome.PiuGameError), Of(ImportOutcome.CredentialRejected),
                Of(ImportOutcome.PiuScoresError, ImportOutcome.Interrupted));
        }).ToArray();
    }
}
