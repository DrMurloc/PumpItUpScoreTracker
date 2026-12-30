namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class Answer<T>
{
    private int _times;
    private Task _coming = Task.CompletedTask;

    public T? Value { get; private set; }

    public bool IsHere { get; private set; }

    public bool HasFailed { get; private set; }

    public bool IsOnItsWay => !IsHere && !HasFailed;

    public bool IsStillToAsk => _times == 0 || HasFailed;

    public Task ComeAsync(Func<Task<T?>> ask)
    {
        return _coming = AskAsync(ask);
    }

    public async Task<bool> ComesAsync()
    {
        await Task.WhenAny(_coming);
        return IsHere;
    }

    public void Put(T? value)
    {
        _times++;
        (Value, IsHere, HasFailed) = (value, true, false);
    }

    public void Fail()
    {
        (Value, IsHere, HasFailed) = (default, false, true);
    }

    private async Task AskAsync(Func<Task<T?>> ask)
    {
        var mine = ++_times;
        (IsHere, HasFailed) = (false, false);
        try
        {
            var value = await ask();
            if (mine == _times) (Value, IsHere) = (value, true);
        }
        catch when (mine != _times)
        {
        }
    }
}
