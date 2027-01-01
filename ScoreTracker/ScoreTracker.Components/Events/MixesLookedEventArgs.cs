namespace ScoreTracker.Components;

public sealed class MixesLookedEventArgs : EventArgs
{
    public int Number { get; set; }

    public string To { get; set; } = "";

    public bool IsResting { get; set; }
}
