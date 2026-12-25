using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapRuns(IDateTimeOffsetAccessor dateTime)
{
    private static readonly TimeSpan AfterATry = TimeSpan.FromHours(1);

    private readonly HashSet<Guid> _meanwhile = new();
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private DateTimeOffset? _triedAt;

    public async Task<IDisposable> Start(CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        lock (_meanwhile) _meanwhile.Clear();
        return new Run(this);
    }

    public void HadATurn(Guid userId)
    {
        lock (_meanwhile) _meanwhile.Add(userId);
    }

    public IReadOnlySet<Guid> WhoHadATurnMeanwhile()
    {
        lock (_meanwhile) return _meanwhile.ToHashSet();
    }

    public bool MayStartForAnImport()
    {
        lock (_meanwhile)
        {
            if (_oneAtATime.CurrentCount == 0 || dateTime.Now < _triedAt + AfterATry) return false;

            _triedAt = dateTime.Now;
            return true;
        }
    }

    private void End()
    {
        lock (_meanwhile) _triedAt = dateTime.Now;
        _oneAtATime.Release();
    }

    private sealed class Run(RecapRuns runs) : IDisposable
    {
        public void Dispose()
        {
            runs.End();
        }
    }
}
