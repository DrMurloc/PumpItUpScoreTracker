namespace ScoreTracker.Components;

[Says("One of up to 90 equal pieces of the song.")]
public sealed record SongBar([property: Says("How many steps it has, from 0 to 1. The fullest piece is 1.")] double Height)
{
    [Says("`Hard` is yellow, `Hardest` red.")]
    public Hardness How { get; init; }
}
