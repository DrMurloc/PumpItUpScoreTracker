namespace ScoreTracker.Domain.Services;

public abstract class WaitingForQuiet<TWho> where TWho : notnull
{
    private readonly Dictionary<TWho, DateTimeOffset> _quietAt = new();

    public bool StartWaiting(TWho who, DateTimeOffset quietAt)
    {
        lock (_quietAt)
        {
            var isFirst = !_quietAt.ContainsKey(who);
            _quietAt[who] = quietAt;
            return isFirst;
        }
    }

    public bool TryStopWaiting(TWho who, DateTimeOffset now, out DateTimeOffset quietAt)
    {
        lock (_quietAt)
        {
            if (_quietAt.TryGetValue(who, out quietAt) && quietAt > now) return false;

            _quietAt.Remove(who);
            return true;
        }
    }
}
