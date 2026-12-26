namespace ScoreTracker.Components;

public sealed class SaveStoppedEventArgs : EventArgs
{
    public int Wrong { get; set; }
}
