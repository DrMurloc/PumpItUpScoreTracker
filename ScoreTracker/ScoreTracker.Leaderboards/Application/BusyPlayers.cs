using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class BusyPlayers
{
    private readonly Dictionary<(Guid UserId, MixEnum Mix), DateTimeOffset> _quietAt = new();

    public bool StartWaiting(Guid userId, MixEnum mix, DateTimeOffset quietAt)
    {
        lock (_quietAt)
        {
            var isFirst = !_quietAt.ContainsKey((userId, mix));
            _quietAt[(userId, mix)] = quietAt;
            return isFirst;
        }
    }

    public bool TryStopWaiting(Guid userId, MixEnum mix, DateTimeOffset now, out DateTimeOffset quietAt)
    {
        lock (_quietAt)
        {
            if (_quietAt.TryGetValue((userId, mix), out quietAt) && quietAt > now) return false;

            _quietAt.Remove((userId, mix));
            return true;
        }
    }
}
