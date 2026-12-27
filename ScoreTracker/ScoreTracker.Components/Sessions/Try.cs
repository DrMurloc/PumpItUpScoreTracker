namespace ScoreTracker.Components;

[Says("One play of a chart.")]
public sealed record Try(
    [property: Says("How far into the song it got, from 0 to 100.")] double Far,
    [property: Says("The day, already in the reader’s language: “19 Oct”. Plays of one day have the same words.")] string Day,
    [property: Says("What it was: “Stage break, 87% in”, “Broken at 902,416”, or the score that passed it.")] string What);
