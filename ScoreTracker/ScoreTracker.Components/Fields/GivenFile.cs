namespace ScoreTracker.Components;

public sealed record GivenFile(string Name, long Size)
{
    private const int NameThatNeedsNoCut = 16;
    private const int MostAtTheEnd = 12;
    private const int BeforeItsEnding = 5;

    public long? Was { get; init; }

    public string? Refusal { get; init; }

    public bool IsBeingMadeSmaller { get; init; }

    public bool HasStopped { get; init; }

    public bool StartsAgain { get; init; }

    internal string Ending => Name.LastIndexOf('.') is var at and >= 0 ? Name[(at + 1)..].ToLowerInvariant() : "";

    internal (string Start, string End)? Halves
    {
        get
        {
            if (Name.Length <= NameThatNeedsNoCut) return null;
            var cut = Name.Length - Math.Min(MostAtTheEnd, Name.Length - Name.LastIndexOf('.') + BeforeItsEnding);
            if (char.IsLowSurrogate(Name[cut])) cut--;
            return (Name[..cut], Name[cut..]);
        }
    }
}
