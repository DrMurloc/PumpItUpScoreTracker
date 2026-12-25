using ScoreTracker.Domain.Models.Titles.Phoenix2;

namespace ScoreTracker.Recaps.Contracts;

public static class CoOpLadder
{
    private const string BeforeTheName = "[CO-OP] ";

    public static readonly IReadOnlyList<CoOpRung> Rungs = Phoenix2TitleList.BuildList().OfType<Phoenix2CoOpTitle>()
        .OrderBy(title => title.RequiredRating)
        .Select(title => new CoOpRung(title.Name, title.Name.ToString().Replace(BeforeTheName, string.Empty),
            title.RequiredRating)).ToArray();
}

[ExcludeFromCodeCoverage]
public sealed record CoOpRung(string Title, string Name, int Rating);
