namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record PhotoScreen(string Key, double Wide, double High, double SentenceTakes,
    IReadOnlyList<(double Letters, double Face)> Sizes, double HeadInTheBack, int BesideYou, double You,
    (double Smallest, double Biggest, double Wide) NameInFront, (double Letters, double Wide) WordsBelow)
{
    private const double Fingertip = 3.8;

    public static readonly IReadOnlyList<PhotoScreen> All =
    [
        new("p", 37.8, 64.6, 5.6, [(2.1, 5.4), (1.9, 4.6), (1.75, 3.9), (1.6, 3.4), (1.6, 2.9)], 2.78, 4, 9.8,
            (1.6, 1.8, 6.6), (2.1, 24)),
        new("t", 53.4, 64.4, 5.6, [(2.2, 5.8), (2, 5), (1.8, 4.2), (1.65, 3.5)], 3.1, 4, 12.4, (1.6, 1.9, 9.8), (2.1, 40)),
        new("q", 73, 55.4, 2.4, [(2.2, 6), (2, 5.2), (1.8, 4.2), (1.65, 3.5), (1.6, 3.05)], 3.1, 6, 11.4,
            (1.6, 1.9, 9.4), (2.4, 54)) { BesideTheNameplate = 6.8 },
        new("w", 89, 60.8, 4, [(2.3, 6), (2.1, 5.2), (1.9, 4.4), (1.8, 3.6), (1.8, 3.1)], 3.5, 8, 12.4, (1.8, 2, 8.9),
            (2.6, 68)) { SmallestName = 1.8, NarrowestPerson = 4 },
        new("x", 114, 60.8, 4, [(2.4, 6.6), (2.2, 5.8), (2, 4.9), (1.9, 4.3), (1.8, 3.7), (1.8, 3.1)], 3.7, 8, 12.4,
            (1.8, 2, 8.9), (2.6, 90)) { SmallestName = 1.8, NarrowestPerson = 4 }
    ];

    public double BesideTheNameplate { get; private init; }

    public double SmallestName { get; private init; } = 1.6;

    public double NarrowestPerson { get; private init; } = Fingertip;
}
