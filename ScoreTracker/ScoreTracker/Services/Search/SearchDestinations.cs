using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.Search;

public sealed record SearchDestinations(
    string Language,
    IReadOnlyList<SearchPage> Pages,
    IReadOnlyList<SearchFolders> Folders,
    IReadOnlyList<string> TierListWords,
    IReadOnlyList<SearchMix> Mixes,
    IReadOnlyList<string> Communities);

public sealed record SearchTexts(string Name, string? Line, IReadOnlyList<string> Words);

public sealed record SearchPage(
    string Id,
    string To,
    string Icon,
    string Name,
    string Line,
    IReadOnlyList<string> Words,
    string? Where,
    string? Under,
    bool InMenu,
    bool SignIn,
    SearchTexts? English,
    IReadOnlyList<string>? OldNames = null);

public sealed record SearchFolders(
    string Side,
    string To,
    IReadOnlyList<int> Levels,
    string Name,
    IReadOnlyList<string> Words,
    SearchTexts English)
{
    public static string LetterOf(ChartTypeCategory side)
    {
        return side.GetShortHand()[..1].ToLowerInvariant();
    }
}

public sealed record SearchMix(string Id, string Name, IReadOnlyList<string> Words);
