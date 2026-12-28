namespace ScoreTracker.Tests.Components;

internal sealed class ClockInHand : TimeProvider
{
    private readonly List<Timer> _timers = new();
    private TimeSpan _now;

    public bool IsWaitedOn
    {
        get
        {
            lock (_timers) return _timers.Count > 0;
        }
    }

    public void Turn(TimeSpan by)
    {
        _now += by;
        Timer[] due;
        lock (_timers) due = _timers.Where(t => t.Due <= _now).ToArray();
        foreach (var timer in due) timer.Ring();
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, () => callback(state), _now + dueTime);
        lock (_timers) _timers.Add(timer);
        return timer;
    }

    private sealed class Timer(ClockInHand clock, Action ring, TimeSpan due) : ITimer
    {
        public TimeSpan Due { get; } = due;

        public void Ring()
        {
            Dispose();
            ring();
        }

        public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();

        public void Dispose()
        {
            lock (clock._timers) clock._timers.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
