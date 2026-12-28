using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class AchievementProofs
{
    private static readonly IReadOnlySet<Achievement2026> WithoutALineInTheDeck = new HashSet<Achievement2026>
    {
        Achievement2026.TheLastStand, Achievement2026.OneSmallStep
    };

    private static readonly IReadOnlySet<Achievement2026> OnTheirOwnPageAlone = new HashSet<Achievement2026>
    {
        Achievement2026.AndStayDown, Achievement2026.ACoolMillion, Achievement2026.AnyDayNow, Achievement2026.ClearlyHasFriends,
        Achievement2026.FriendshipIsMagic, Achievement2026.TechnicallyNumberOneInTheWorld
    };

    private static readonly IReadOnlyDictionary<Achievement2026, Func<Deed, AchievementProof>> NotInNumbers =
        new Dictionary<Achievement2026, Func<Deed, AchievementProof>>
        {
            [Achievement2026.FullDiscography] = did => new AchievementProof.FullDiscography(did.Artist!.Value, did.Number!.Value),
            [Achievement2026.StairwayToHeaven] = did =>
                new AchievementProof.StairwayToHeaven(did.Chart!.Level, did.Chart.Level + did.Number!.Value - 1),
            [Achievement2026.Completionist] = did => new AchievementProof.Completionist(did.Folder!.Value.Type,
                did.Folder.Value.Level, did.Number!.Value, did.Of!.Value),
            [Achievement2026.SpecialSnowflake] = did => new AchievementProof.SpecialSnowflake(did.Title!.Value, did.ShareOfThemAll()),
            [Achievement2026.YouKnowPumpItUpDoesntDoLampsRight] = did =>
                new AchievementProof.YouKnowPumpItUpDoesntDoLampsRight(did.Folder!.Value.Type, did.Folder.Value.Level,
                    did.Number!.Value, did.Of!.Value)
        };

    public static AchievementProof? ProofOf(Achievement2026 achievement, Deed did)
    {
        return OnTheirOwnPageAlone.Contains(achievement) ? null : WhatTheyDid(achievement, did);
    }

    public static AchievementProof? WhatTheyDid(Achievement2026 achievement, Deed did)
    {
        return WithoutALineInTheDeck.Contains(achievement) ? null
            : WhatNumbersDontTell(achievement, did) ?? did.InNumbers().ProofOf(achievement);
    }

    public static AchievementProof? WhatNumbersDontTell(Achievement2026 achievement, Deed did)
    {
        return NotInNumbers.TryGetValue(achievement, out var proof) ? proof(did) : null;
    }
}
