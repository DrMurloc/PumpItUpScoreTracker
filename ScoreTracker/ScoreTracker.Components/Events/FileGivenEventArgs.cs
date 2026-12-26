namespace ScoreTracker.Components;

public sealed class FileGivenEventArgs : EventArgs
{
    public string Name { get; set; } = "";

    public long Size { get; set; }

    public string? Problem { get; set; }

    public bool IsBeingMadeSmaller { get; set; }
}
