namespace ScoreTracker.Components;

[Says("One of the thirteen.")]
public sealed record PlayMark(
    [property: Says("`Top50`, `Gain`, `Hardmode`, `HardmodeGain`, `Folder`, `Rates`, `First`, `Official`, `Tries`, `Elsewhere`, `OverPhoenix`, `Better` or `FirstPass`. It decides the picture and the order.")]
    PlayMarkKind Kind,
    [property: Says("“#12”, “+5.3” or “9 tries”. An older play has marks without one: the picture stands alone.")]
    string? Number,
    [property: Says("“In your PUMBILITY top 50”. It doesn’t repeat the number.")]
    string Words);

public enum PlayMarkKind
{
    Top50,
    Gain,
    Hardmode,
    HardmodeGain,
    Folder,
    Rates,
    First,
    Official,
    Tries,
    Elsewhere,
    OverPhoenix,
    Better,
    FirstPass
}
