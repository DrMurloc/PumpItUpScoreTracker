using System.Collections.Immutable;
using System.Collections.Concurrent;

namespace ScoreTracker.Web.Services.UiNotifications;

public sealed class UiNotificationHub : IUiNotificationHub
{
    private readonly ConcurrentDictionary<(Type, string), ImmutableHashSet<object>> _subscribers = new();

    public IDisposable Subscribe<T>(string topic, Func<T, Task> handler)
    {
        var key = (typeof(T), topic);
        var listener = new Listener<T>(handler);
        _subscribers.AddOrUpdate(key,
            _ => ImmutableHashSet.Create<object>(listener),
            (_, set) => set.Add(listener));
        return new Subscription(() => Remove(key, listener));
    }

    public async Task PublishAsync<T>(string topic, T message)
    {
        if (!_subscribers.TryGetValue((typeof(T), topic), out var listeners)) return;
        await Task.WhenAll(listeners.Select(async listener =>
        {
            try
            {
                await ((Listener<T>)listener).HearAsync(message);
            }
            catch
            {
            }
        }));
    }

    private void Remove((Type, string) key, object listener)
    {
        _subscribers.AddOrUpdate(key, _ => ImmutableHashSet<object>.Empty, (_, set) => set.Remove(listener));
    }

    private sealed class Listener<T>
    {
        private readonly Func<T, Task> _handler;
        private readonly ExecutionContext _ownContext;

        public Listener(Func<T, Task> handler)
        {
            _handler = handler;
            _ownContext = ExecutionContext.Capture() ??
                          throw new InvalidOperationException("A listener needs a context of its own.");
        }

        public Task HearAsync(T message)
        {
            var heard = Task.CompletedTask;
            ExecutionContext.Run(_ownContext, _ => heard = _handler(message), null);
            return heard;
        }
    }

    private sealed class Subscription : IDisposable
    {
        private Action? _dispose;

        public Subscription(Action dispose)
        {
            _dispose = dispose;
        }

        public void Dispose()
        {
            _dispose?.Invoke();
            _dispose = null;
        }
    }
}
