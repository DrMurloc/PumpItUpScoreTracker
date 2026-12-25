using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class CountSearchHandler : IRequestHandler<CountSearchCommand>
{
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ISearchTallyRepository _tallies;

    public CountSearchHandler(ISearchTallyRepository tallies, IDateTimeOffsetAccessor dateTime)
    {
        _tallies = tallies;
        _dateTime = dateTime;
    }

    public Task Handle(CountSearchCommand request, CancellationToken cancellationToken)
    {
        return _tallies.Increment(DateOnly.FromDateTime(_dateTime.Now.UtcDateTime), request.Ended, request.IsQuestion,
            request.IsPhone, cancellationToken);
    }
}

internal sealed class GetSearchCountsHandler : IRequestHandler<GetSearchCountsQuery, IReadOnlyList<SearchCountRecord>>
{
    private const int DaysBeforeToday = 29;

    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ISearchTallyRepository _tallies;

    public GetSearchCountsHandler(ISearchTallyRepository tallies, IDateTimeOffsetAccessor dateTime)
    {
        _tallies = tallies;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<SearchCountRecord>> Handle(GetSearchCountsQuery request,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_dateTime.Now.UtcDateTime);
        var totals = await _tallies.GetTotalsSince(today.AddDays(-DaysBeforeToday), cancellationToken);
        return new[] { CountsOn(totals, true), CountsOn(totals, false) };
    }

    private static SearchCountRecord CountsOn(IReadOnlyList<SearchTally> totals, bool isPhone)
    {
        var searches = totals.Where(t => t.IsPhone == isPhone).ToArray();
        var foundNothing = searches.Where(t => t.Ended == SearchEnd.LeftWithNothing).ToArray();
        return new SearchCountRecord(isPhone, searches.Sum(t => t.Count), foundNothing.Sum(t => t.Count),
            foundNothing.Where(t => t.IsQuestion).Sum(t => t.Count));
    }
}
