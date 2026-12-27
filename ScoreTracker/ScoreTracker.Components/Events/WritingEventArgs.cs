namespace ScoreTracker.Components;

public sealed class WritingEventArgs : EventArgs
{
    public bool On { get; set; }

    public bool ByEnter { get; set; }

    public bool ThatIsAll { get; set; }
}
