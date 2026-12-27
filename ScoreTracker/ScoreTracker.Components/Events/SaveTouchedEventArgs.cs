namespace ScoreTracker.Components;

public sealed class SaveTouchedEventArgs : EventArgs
{
    public int Touches { get; set; }
}
