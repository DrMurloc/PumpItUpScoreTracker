using MediatR;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class RunQueryHandler(IRunRepository runs) : IRequestHandler<GetLastRunsQuery, IReadOnlyList<LastRunRecord>>,
    IRequestHandler<GetRunsQuery, IReadOnlyList<RunRecord>>,
    IRequestHandler<GetRunHistoryQuery, IReadOnlyList<PastRunRecord>>,
    IRequestHandler<GetRunDaysQuery, RunDaysRecord>,
    IRequestHandler<GetCrashesQuery, IReadOnlyList<RunRecord>>,
    IRequestHandler<GetSiteStartsQuery, IReadOnlyList<SiteStartRecord>>
{
    public Task<IReadOnlyList<LastRunRecord>> Handle(GetLastRunsQuery request, CancellationToken cancellationToken) => runs.GetLast(cancellationToken);

    public Task<IReadOnlyList<RunRecord>> Handle(GetRunsQuery request, CancellationToken cancellationToken) =>
        runs.GetRuns(request.Name, request.Count, cancellationToken);

    public Task<IReadOnlyList<PastRunRecord>> Handle(GetRunHistoryQuery request, CancellationToken cancellationToken) =>
        runs.GetHistory(request.Names, request.Count, cancellationToken);

    public Task<RunDaysRecord> Handle(GetRunDaysQuery request, CancellationToken cancellationToken) =>
        runs.GetDays(request.Since, request.Name, cancellationToken);

    public Task<IReadOnlyList<RunRecord>> Handle(GetCrashesQuery request, CancellationToken cancellationToken) =>
        runs.GetCrashes(request.Since, request.Name, cancellationToken);

    public Task<IReadOnlyList<SiteStartRecord>> Handle(GetSiteStartsQuery request, CancellationToken cancellationToken) =>
        runs.GetStarts(request.Since, cancellationToken);
}
