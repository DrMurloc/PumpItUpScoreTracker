namespace ScoreTracker.Components;

public sealed class FolderPickedEventArgs : EventArgs
{
    public string Folder { get; set; } = "";

    public int Number { get; set; }
}
