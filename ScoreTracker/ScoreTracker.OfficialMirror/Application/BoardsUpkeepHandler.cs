using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class BoardsUpkeepHandler(IOfficialSnapshotRepository snapshots, IDateTimeOffsetAccessor clock)
    : IRequestHandler<GetBoardsUpkeepQuery, BoardsUpkeepRecord>
{
    public async Task<BoardsUpkeepRecord> Handle(GetBoardsUpkeepQuery request, CancellationToken cancellationToken)
    {
        var runs = (await snapshots.GetUnfinishedAndLatestRuns(cancellationToken)).ToLookup(each => each.Mix, each => each.Run);
        var waiting = await snapshots.CountWhatWaits(DateOnly.FromDateTime(clock.Now.UtcDateTime), cancellationToken);
        var toFinish = runs.Count(mix => SweepRuns.NextToFinish(mix, mix.FirstOrDefault(run => run.CompletedAt != null), clock.Now) != null);
        var last = runs[MixEnum.Phoenix2].MaxBy(run => run.StartedAt);
        return new BoardsUpkeepRecord(waiting.Renames, waiting.MissingCharts, toFinish,
            last == null ? null : new BoardsReadRecord(last.StartedAt, last.CompletedAt, last.CompletedAt == null && last.Error != null))
            { Today = new ImportsTodayRecord(waiting.ImportsToday, waiting.ImportsFailedOnPiuGame) };
    }
}
