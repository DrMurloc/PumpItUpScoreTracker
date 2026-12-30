using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record ShownPlay(ScoreJournalEntry Play)
{
    public bool IsYourBest { get; init; }

    public bool IsTheFirstPass { get; init; }

    public int? Better { get; init; }

    private int? Number => Play.Mix.UsesLegacyScoring() ? Play.LegacyScore : Play.Score;

    public static IReadOnlyList<ShownPlay> NewestFirst(IReadOnlyList<ScoreJournalEntry> oldestFirst, MixEnum mix, OwnBest? best)
    {
        var bests = new Dictionary<MixEnum, int?>();
        var shown = oldestFirst.Select(play => Against(new ShownPlay(play), bests)).Reverse().ToArray();
        var yourBest = shown.Length < 2 ? -1 : Array.FindIndex(shown, each => each.Play.Mix == mix && IsIt(each.Play, best));
        if (yourBest >= 0) shown[yourBest] = shown[yourBest] with { IsYourBest = true };
        return shown;
    }

    private static ShownPlay Against(ShownPlay shown, Dictionary<MixEnum, int?> bests)
    {
        if (shown.Play.IsBroken || shown.Play.IsStageBroken) return shown;
        var isTheFirstPass = !bests.TryGetValue(shown.Play.Mix, out var before);
        if (before == null || shown.Number > before) bests[shown.Play.Mix] = shown.Number;
        return shown with { IsTheFirstPass = isTheFirstPass, Better = shown.Number - before };
    }

    private static bool IsIt(ScoreJournalEntry play, OwnBest? best) => !play.IsStageBroken && best switch
    {
        { InPoints: { } points } => play.Score == points.Score && play.IsBroken == points.IsBroken,
        { InLetters: { } letters } => play.LegacyGrade == letters.LetterGrade && play.LegacyScore == letters.Score && play.IsBroken == letters.IsBroken,
        _ => false
    };
}
