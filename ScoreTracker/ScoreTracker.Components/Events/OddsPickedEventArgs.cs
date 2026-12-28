namespace ScoreTracker.Components;

public sealed class OddsPickedEventArgs : EventArgs
{
    public string Folder { get; set; } = "";

    public int By { get; set; }
}
