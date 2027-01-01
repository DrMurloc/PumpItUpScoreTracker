using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Application;

internal sealed class StepChartDesk
{
    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _oneLoads = new(1, 1);
    private StepFilesRecord? _found;
    private StepFilesLookRecord? _look;
    private StepChartWorkRecord? _work;

    public (StepFilesRecord? Found, StepFilesLookRecord? Look, StepChartWorkRecord? Work) Now
    {
        get
        {
            lock (_gate) return (_found, _look, _work);
        }
    }

    public bool IsWorkOpen => Now.Work is { IsOver: false };

    public bool TryLook(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_look is { IsOver: false } || _work is { IsOver: false }) return false;
            (_look, _found, _work) = (new StepFilesLookRecord(now), null, null);
            return true;
        }
    }

    public void Found(StepFilesRecord files)
    {
        lock (_gate) (_look, _found) = (null, files);
    }

    public void EndLook(Func<StepFilesLookRecord, StepFilesLookRecord> how)
    {
        lock (_gate) _look = how(_look!);
    }

    public bool TryWork(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_found == null || _work is { IsOver: false }) return false;
            _work = new StepChartWorkRecord(now, _found);
            return true;
        }
    }

    public void Write(Func<StepChartWorkRecord, StepChartWorkRecord> further)
    {
        lock (_gate)
            if (_work is { IsOver: false })
                _work = further(_work);
    }

    public void IsLoaded()
    {
        lock (_gate)
        {
            if (_work is { IsOver: false, Step: not StepChartStep.Loading }) return;
            (_found, _work) = (null, _work is { Step: StepChartStep.Loading } ? _work with { IsLoaded = true, StoppedBy = null } : null);
        }
    }

    public async Task<IDisposable> TakeTurn(CancellationToken cancellationToken)
    {
        await _oneLoads.WaitAsync(cancellationToken);
        return new Turn(_oneLoads);
    }

    private sealed class Turn(SemaphoreSlim oneLoads) : IDisposable
    {
        public void Dispose() => oneLoads.Release();
    }
}
