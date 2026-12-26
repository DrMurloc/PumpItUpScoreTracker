using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

internal sealed class Relay : IAsyncDisposable
{
    private readonly IPEndPoint _to;
    private readonly int _port;
    private CancellationTokenSource _line = new();
    private TcpListener _listener = null!;
    private TaskCompletionSource? _held;
    private bool _holdsOnlyWhatIsSent;

    public Relay(Uri to)
    {
        _to = new IPEndPoint(IPAddress.Loopback, to.Port);
        Restore();
        _port = ((IPEndPoint)_listener.LocalEndpoint).Port;
    }

    public Uri Address => new($"http://127.0.0.1:{_port}");

    public TimeSpan EachWay { get; set; }

    public void Cut()
    {
        _line.Cancel();
        _listener.Stop();
    }

    public void Restore()
    {
        _line = new CancellationTokenSource();
        _held = null;
        _listener = new TcpListener(IPAddress.Loopback, _port);
        _listener.Start();
        _ = TakeAsync(_listener, _line.Token);
    }

    public void Hold(bool onlyWhatIsSent = false)
    {
        _holdsOnlyWhatIsSent = onlyWhatIsSent;
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void LetGo() => _held?.TrySetResult();

    public ValueTask DisposeAsync()
    {
        Cut();
        return ValueTask.CompletedTask;
    }

    private async Task TakeAsync(TcpListener listener, CancellationToken cut)
    {
        try
        {
            while (true) _ = JoinAsync(await listener.AcceptTcpClientAsync(cut), cut);
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }
    }

    private async Task JoinAsync(TcpClient near, CancellationToken cut)
    {
        using (near)
        using (var far = new TcpClient { NoDelay = true })
        {
            try
            {
                near.NoDelay = true;
                await far.ConnectAsync(_to, cut);
                await Task.WhenAny(CarryAsync(near, far, true, cut), CarryAsync(far, near, false, cut));
            }
            catch (Exception e) when (e is OperationCanceledException or SocketException or IOException)
            {
            }
        }
    }

    private async Task CarryAsync(TcpClient from, TcpClient to, bool isSent, CancellationToken cut)
    {
        var under = Channel.CreateUnbounded<(byte[] Bytes, long Due)>();
        var writing = Task.Run(async () =>
        {
            await foreach (var (bytes, due) in under.Reader.ReadAllAsync(cut))
            {
                var early = due - Environment.TickCount64;
                if (early > 0) await Task.Delay((int)early, cut);
                if (_held is { } held && (isSent || !_holdsOnlyWhatIsSent)) await held.Task.WaitAsync(cut);
                await to.GetStream().WriteAsync(bytes, cut);
            }
        }, cut);
        var buffer = new byte[16384];
        try
        {
            int read;
            while ((read = await from.GetStream().ReadAsync(buffer, cut)) > 0)
                under.Writer.TryWrite((buffer[..read], Environment.TickCount64 + (long)EachWay.TotalMilliseconds));
        }
        finally
        {
            under.Writer.Complete();
        }

        await writing;
    }
}
