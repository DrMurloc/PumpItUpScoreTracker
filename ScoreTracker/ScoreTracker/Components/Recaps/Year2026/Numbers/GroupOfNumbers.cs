namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public abstract record GroupOfNumbers(string Id, string Name)
{
    private const int TheRuleAndTheName = 2;

    public int Height => Lines + TheRuleAndTheName;

    protected abstract int Lines { get; }

    public abstract void TakeRoom(RoomForNumbers room);
}
