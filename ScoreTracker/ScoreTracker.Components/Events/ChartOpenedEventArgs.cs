namespace ScoreTracker.Components;

public sealed class ChartOpenedEventArgs : EventArgs
{
    public string Open { get; set; } = "";

    public int Number { get; set; }
}
