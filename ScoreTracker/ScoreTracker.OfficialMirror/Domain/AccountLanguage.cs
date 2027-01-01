namespace ScoreTracker.OfficialMirror.Domain;

internal sealed class AccountLanguage
{
    private readonly Lock _gate = new();
    private int _imports;
    private TaskCompletionSource? _taken;

    public async Task<IDisposable> KeepEnglish(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task free;
            lock (_gate)
            {
                if (_taken == null)
                {
                    _imports++;
                    return new Hold(() => _imports--, _gate);
                }

                free = _taken.Task;
            }

            await free.WaitAsync(cancellationToken);
        }
    }

    public IDisposable? TryTake()
    {
        lock (_gate)
        {
            if (_imports > 0 || _taken != null) return null;
            var mine = _taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return new Hold(() =>
            {
                _taken = null;
                mine.SetResult();
            }, _gate);
        }
    }

    private sealed class Hold(Action letGo, Lock gate) : IDisposable
    {
        private Action? _letGo = letGo;

        public void Dispose()
        {
            lock (gate)
            {
                _letGo?.Invoke();
                _letGo = null;
            }
        }
    }
}
