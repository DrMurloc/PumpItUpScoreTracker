namespace ScoreTracker.Recaps.Application;

internal sealed class RecapGate
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    public async Task<IDisposable> Enter(CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        return new Release(_oneAtATime);
    }

    private sealed class Release(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose()
        {
            gate.Release();
        }
    }
}
