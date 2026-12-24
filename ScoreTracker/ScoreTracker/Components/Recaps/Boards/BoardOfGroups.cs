using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Boards;

public sealed record KindOfGroup(string Key, string Class, string Title, Sentence? Rule, RankedAmong Among,
    IReadOnlyList<BoardOfGroups> Boards);

public sealed record BoardOfGroups(string Name, string? Meaning, IReadOnlyList<RowOnABoard> Rows)
{
    public int? OwnPlace => Rows.FirstOrDefault(row => row.IsYours)?.Place;
}

public sealed record RowOnABoard(int Place, string Name, AroundANumber Figure, double Share)
{
    private const double BetweenWords = .22;

    public string? Flag { get; init; }

    public bool IsYours { get; init; }

    public bool HasNoName { get; init; }

    public bool SaysWhatIsCounted { get; init; }

    public double WidthOfItsName => TitleFace.WidthOf(TitleFace.WordsOf(Name), BetweenWords);
}
