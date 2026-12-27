namespace ScoreTracker.Components;

public sealed class SwitchedEventArgs : EventArgs
{
    public IReadOnlyList<string> Ids { get; set; } = [];

    public bool On { get; set; }

    public int Number { get; set; }
}
