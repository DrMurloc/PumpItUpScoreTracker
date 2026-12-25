using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheWholeSet
{
    public static WholeSetSlide Of(TheirYear year, WhoTheyAre who, IReadOnlyDictionary<Achievement2026, Deed> achievements,
        Morning morning)
    {
        var badges = Badges.All.Keys.Where(year.Year.Holds).ToArray();
        return new WholeSetSlide(1 + (who.Type == null ? 0 : 1) + achievements.Count + badges.Length)
        {
            WhatYouDid = badges.Select(badge => (Proof?)year.Year.ProofOf(badge, morning.Compared.MostPeople))
                .Concat(achievements.Select(done => AchievementProofs.WhatTheyDid(done.Key, done.Value))).OfType<Proof>().ToArray(),
            HoldersWithYou = year.Year.Player.IsSecondAccount
                ? morning.HoldersWithTheSecondAccount(year, badges, achievements.Keys)
                : null
        };
    }
}
