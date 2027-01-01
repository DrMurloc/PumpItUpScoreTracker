using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Application;

internal sealed class PatchDesk
{
    private readonly Lock _gate = new();
    private PatchGatheringRecord? _gathering;
    private PatchFoundRecord? _found;
    private bool _isTaken;

    public (PatchGatheringRecord? Gathering, PatchFoundRecord? Found) Now
    {
        get
        {
            lock (_gate) return (_gathering, _found);
        }
    }

    public IDisposable? TryTake()
    {
        lock (_gate)
        {
            if (_isTaken) return null;
            _isTaken = true;
            return new Hold(this);
        }
    }

    public IDisposable? TryBegin(DateTimeOffset now, string? version = null)
    {
        lock (_gate)
        {
            if (_isTaken) return null;
            _isTaken = true;
            _gathering = new PatchGatheringRecord(now) { Version = version };
            return new Hold(this);
        }
    }

    public void Write(Func<PatchGatheringRecord, PatchGatheringRecord> further)
    {
        lock (_gate) _gathering = further(_gathering!);
    }

    public void Find(PatchFoundRecord found)
    {
        lock (_gate) (_gathering, _found) = (null, found);
    }

    public void IsGathered()
    {
        lock (_gate) _found = null;
    }

    private sealed class Hold(PatchDesk desk) : IDisposable
    {
        public void Dispose()
        {
            lock (desk._gate) desk._isTaken = false;
        }
    }
}
