namespace ScoreTracker.Components;

public sealed class LightPickedEventArgs : EventArgs
{
    public int Number { get; set; }

    public string? To { get; set; }

    public string? Inside { get; set; }
}
