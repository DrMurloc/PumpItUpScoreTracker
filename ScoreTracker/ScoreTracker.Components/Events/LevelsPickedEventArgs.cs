namespace ScoreTracker.Components;

public sealed class LevelsPickedEventArgs : EventArgs
{
    public int Number { get; set; }

    public string? To { get; set; }

    public int? Typed { get; set; }

    public bool Enters { get; set; }
}
