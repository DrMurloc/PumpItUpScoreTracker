namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class Answer<T>
{
    private bool _wasAsked;

    public T? Value { get; private set; }

    public bool IsHere { get; private set; }

    public bool HasFailed { get; private set; }

    public bool IsOnItsWay => !IsHere && !HasFailed;

    public bool IsStillToAsk => !_wasAsked || HasFailed;

    public async Task ComeAsync(Func<Task<T?>> ask)
    {
        (_wasAsked, IsHere, HasFailed) = (true, false, false);
        Value = await ask();
        IsHere = true;
    }

    public void Fail() => HasFailed = true;
}
