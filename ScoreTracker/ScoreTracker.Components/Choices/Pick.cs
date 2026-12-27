using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed class Pick<T>
{
    private T? _picked;
    private int _running;
    private int _told;

    public T Or(T holds) => _running > 0 ? _picked! : holds;

    public async Task TellAsync(T picked, EventCallback<T> to)
    {
        var mine = ++_told;
        (_picked, _running) = (picked, mine);
        try
        {
            await to.InvokeAsync(picked);
        }
        finally
        {
            if (_running == mine) _running = 0;
        }
    }
}
