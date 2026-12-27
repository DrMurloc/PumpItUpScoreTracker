namespace ScoreTracker.Components;

public sealed class WritingEventArgs : EventArgs
{
    public bool On { get; set; }

    public bool ByEnter { get; set; }

    public int TooMany { get; set; }

    public bool IsHalfTyped { get; set; }

    public bool IsTakenBack { get; set; }

    public int? Pick { get; set; }

    public bool ThatIsAll { get; set; }
}
