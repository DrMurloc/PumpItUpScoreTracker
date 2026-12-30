namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class Answer<T>
{
    public T? Value { get; private set; }

    public bool IsHere { get; private set; }

    public bool HasFailed { get; private set; }

    public bool IsOnItsWay => !IsHere && !HasFailed;

    public async Task ComeAsync(Func<Task<T?>> ask)
    {
        (IsHere, HasFailed) = (false, false);
        Value = await ask();
        IsHere = true;
    }

    public void Fail() => HasFailed = true;
}
