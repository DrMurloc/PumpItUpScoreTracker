namespace ScoreTracker.Components;

public sealed class OpenChangedEventArgs : EventArgs
{
    public string Id { get; set; } = "";

    public bool Open { get; set; }
}
