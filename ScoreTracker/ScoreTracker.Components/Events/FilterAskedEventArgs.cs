namespace ScoreTracker.Components;

public sealed class FilterAskedEventArgs : EventArgs
{
    public int Put { get; set; }

    public int Number { get; set; }

    public string Text { get; set; } = "";

    public int? Caret { get; set; }

    public string? Before { get; set; }

    public int? From { get; set; }

    public int? To { get; set; }

    public FilterWish Wish { get; set; }

    public bool Finger { get; set; }

    public bool Keeps { get; set; }

    public bool Leaves { get; set; }

    public bool IsLaid { get; set; }

    public int? Mended { get; set; }

    public string? Looks { get; set; }

    public bool? Fields { get; set; }
}
