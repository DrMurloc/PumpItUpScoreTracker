using MassTransit;
using MediatR;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class BrokenRecordCleanupSaga : IRequestHandler<GetBrokenRecordCountsQuery,
        IReadOnlyList<BrokenRecordCount>>,
    IRequestHandler<DeleteBrokenRecordsCommand, int>
{
    private readonly IBus _bus;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IPhoenixRecordRepository _records;

    public BrokenRecordCleanupSaga(IPhoenixRecordRepository records, IBus bus,
        IDateTimeOffsetAccessor dateTime)
    {
        _records = records;
        _bus = bus;
        _dateTime = dateTime;
    }

    public async Task<int> Handle(DeleteBrokenRecordsCommand request, CancellationToken cancellationToken)
    {
        var removed = 0;
        foreach (var mix in Cleanable(request.Mixes))
        {
            var count = await _records.DeleteBrokenRecords(mix, request.UserId, cancellationToken);
            if (count == 0) continue;

            removed += count;
            await _bus.Publish(new StoredScoresChangedEvent(request.UserId, mix), cancellationToken);
            await _bus.Publish(
                PlayerScoresUpdatedEvent.Create(_dateTime.Now, request.UserId, mix,
                    Array.Empty<PlayerScoresUpdatedEvent.ScoreChange>()),
                cancellationToken);
        }

        return removed;
    }

    public async Task<IReadOnlyList<BrokenRecordCount>> Handle(GetBrokenRecordCountsQuery request,
        CancellationToken cancellationToken)
    {
        var counts = new List<BrokenRecordCount>();
        foreach (var mix in Cleanable(Enum.GetValues<MixEnum>()))
            counts.Add(new BrokenRecordCount(mix,
                await _records.CountBrokenRecords(mix, request.UserId, cancellationToken)));

        return counts;
    }

    private static IEnumerable<MixEnum> Cleanable(IEnumerable<MixEnum> mixes)
    {
        return mixes.Distinct().Where(m => !m.UsesLegacyScoring());
    }
}
