using System.Diagnostics;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Data.Clients;

public sealed class GatewayStateTracker
{
    private readonly object _gate = new();
    private readonly Func<long> _timestamp;
    private long _disconnectedAt;
    private BotGatewayState _state = BotGatewayState.NotStarted;

    public GatewayStateTracker() : this(Stopwatch.GetTimestamp)
    {
    }

    public GatewayStateTracker(Func<long> timestamp)
    {
        _timestamp = timestamp;
    }

    public BotGatewayStatus Status
    {
        get
        {
            lock (_gate)
            {
                return _state switch
                {
                    BotGatewayState.NotStarted => BotGatewayStatus.NotStarted,
                    BotGatewayState.Connected => BotGatewayStatus.Connected,
                    _ => BotGatewayStatus.DisconnectedSince(
                        Stopwatch.GetElapsedTime(_disconnectedAt, _timestamp()))
                };
            }
        }
    }

    public void Starting()
    {
        lock (_gate)
        {
            _state = BotGatewayState.Disconnected;
            _disconnectedAt = _timestamp();
        }
    }

    public void Connected()
    {
        lock (_gate)
        {
            _state = BotGatewayState.Connected;
        }
    }

    public void Disconnected()
    {
        lock (_gate)
        {
            if (_state == BotGatewayState.Disconnected) return;
            _state = BotGatewayState.Disconnected;
            _disconnectedAt = _timestamp();
        }
    }
}
