using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Application;

internal sealed class PatchDesk
{
    private readonly Lock _gate = new();
    private PatchGatheringRecord? _gathering;
    private PatchPlanRecord? _plan;

    public (PatchGatheringRecord? Gathering, PatchPlanRecord? Plan) Now
    {
        get
        {
            lock (_gate) return (_gathering, _plan);
        }
    }

    public bool TryBegin(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_gathering is { IsOver: false }) return false;
            _gathering = new PatchGatheringRecord(now);
            return true;
        }
    }

    public void Write(Func<PatchGatheringRecord, PatchGatheringRecord> further, PatchPlanRecord? plan = null)
    {
        lock (_gate)
        {
            _gathering = further(_gathering!);
            _plan = plan ?? _plan;
        }
    }
}
