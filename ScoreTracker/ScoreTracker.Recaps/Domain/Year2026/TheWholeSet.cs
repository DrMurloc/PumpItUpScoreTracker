using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheWholeSet
{
    public static WholeSetSlide Of(PlayersYear year, IReadOnlyDictionary<Achievement2026, Deed> achievements, RecapSummary summary,
        Everybody everybody)
    {
        return new WholeSetSlide(1 + (summary.Type == null ? 0 : 1) + achievements.Count + summary.Badges.Count)
        {
            WhatYouDid = summary.Badges.Select(badge => (Proof?)year.ProofOf(badge, year.Crowd.MostPeople))
                .Concat(achievements.Select(done => AchievementProofs.WhatTheyDid(done.Key, done.Value))).OfType<Proof>().ToArray(),
            HoldersWithYou = summary.IsSecondAccount ? everybody.HoldersWith(year, summary) : null
        };
    }
}
