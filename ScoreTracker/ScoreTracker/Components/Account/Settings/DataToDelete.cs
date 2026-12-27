using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record DataToDelete(IReadOnlyList<MixEnum> Mixes, ScoreDeletionItems Scores, ContributionDeletionItems Contributions, bool IsEveryMix = false)
{
    public static readonly DataToDelete AtFirst = new([], ScoreDeletionItems.BestScores, ContributionDeletionItems.None);

    public static readonly DataToDelete Nothing = AtFirst with { Scores = ScoreDeletionItems.None };

    public bool HasScores => Mixes.Count > 0 && Scores != ScoreDeletionItems.None;

    public bool HasBestScores => Mixes.Count > 0 && Scores.HasFlag(ScoreDeletionItems.BestScores);

    public bool HasContributions => Contributions != ContributionDeletionItems.None;

    public bool IsNothing => !HasScores && !HasContributions;

    public DataToDelete On(IReadOnlySet<MixEnum> mixes, IReadOnlyList<MixEnum> all)
    {
        return this with { Mixes = all.Where(mixes.Contains).ToArray(), IsEveryMix = all.All(mixes.Contains), Scores = mixes.Count == 0 ? ScoreDeletionItems.None : Scores };
    }

    public DataToDelete With(ScoreDeletionItems item, bool isPicked)
    {
        return this with { Scores = isPicked ? Scores | item : Scores & ~item };
    }

    public DataToDelete With(ContributionDeletionItems item, bool isPicked)
    {
        return this with { Contributions = isPicked ? Contributions | item : Contributions & ~item };
    }

    public bool TakesTheBestScoresOf(MixEnum mix)
    {
        return HasBestScores && Mixes.Contains(mix);
    }

    public string InAWord(IStringLocalizer<App> l)
    {
        if (IsNothing) return l["Select what to delete"];
        if (!HasBestScores) return l["Delete the data I selected"];
        return IsEveryMix ? l["Delete all my scores"] : l["Delete my {0} scores", InWords.ListOf(Names)];
    }

    public string WhatIsReset(IStringLocalizer<App> l)
    {
        if (IsNothing) return l["Pick what should go, and it’s crossed out above before you press."];
        if (!HasBestScores) return l["What you picked goes, and nothing else does."];
        if (IsEveryMix) return l["Your PUMBILITY, your titles and your folder progress are reset everywhere."];
        var mixes = Names.Length == 1 ? Names[0] : l["{0} and {1}", InWords.ListOf(Names[..^1]), Names[^1]];
        return $"{l["Your PUMBILITY, your titles and your folder progress are reset on {0}.", mixes]} {l["Other mixes are untouched."]}";
    }

    private string[] Names => Mixes.Select(mix => mix.GetName()).ToArray();
}
