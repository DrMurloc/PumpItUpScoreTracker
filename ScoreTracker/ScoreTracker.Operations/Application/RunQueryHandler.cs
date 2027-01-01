using MediatR;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class RunQueryHandler(IRunRepository runs) : IRequestHandler<GetLastRunsQuery, IReadOnlyList<RunRecord>>,
    IRequestHandler<GetRunsQuery, IReadOnlyList<RunRecord>>,
    IRequestHandler<GetCrashesQuery, IReadOnlyList<RunRecord>>,
    IRequestHandler<GetSiteStartsQuery, IReadOnlyList<SiteStartRecord>>
{
    public Task<IReadOnlyList<RunRecord>> Handle(GetLastRunsQuery request, CancellationToken cancellationToken) => runs.GetLast(cancellationToken);

    public Task<IReadOnlyList<RunRecord>> Handle(GetRunsQuery request, CancellationToken cancellationToken) =>
        runs.GetRuns(request.Name, request.Count, cancellationToken);

    public Task<IReadOnlyList<RunRecord>> Handle(GetCrashesQuery request, CancellationToken cancellationToken) =>
        runs.GetCrashes(request.Since, cancellationToken);

    public Task<IReadOnlyList<SiteStartRecord>> Handle(GetSiteStartsQuery request, CancellationToken cancellationToken) =>
        runs.GetStarts(request.Since, cancellationToken);
}
