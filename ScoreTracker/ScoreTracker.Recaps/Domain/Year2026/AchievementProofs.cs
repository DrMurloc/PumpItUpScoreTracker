using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class AchievementProofs
{
    private static readonly IReadOnlyDictionary<Achievement2026, Func<Deed, AchievementProof>> All =
        new Dictionary<Achievement2026, Func<Deed, AchievementProof>>
        {
            [Achievement2026.IllBeBack] = did => new AchievementProof.IllBeBack(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.OneSingleGreat] = did => new AchievementProof.OneSingleGreat(did.Chart!.Id),
            [Achievement2026.FullDiscography] = did => new AchievementProof.FullDiscography(did.Artist!.Value, did.Number!.Value),
            [Achievement2026.WhatsEveryoneComplainingAbout] = did =>
                new AchievementProof.WhatsEveryoneComplainingAbout(did.Chart!.Id, did.Number!.Value, did.Of!.Value),
            [Achievement2026.TacoCat] = did => new AchievementProof.TacoCat(did.Score!.Value, did.Chart!.Id),
            [Achievement2026.TenNotesFromHome] = did => new AchievementProof.TenNotesFromHome(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.OkayNowICanGoHome] = did => new AchievementProof.OkayNowICanGoHome(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.TitleHunter] = did => new AchievementProof.TitleHunter(did.ShareOfThemAll()),
            [Achievement2026.NewShoes] = did => new AchievementProof.NewShoes(did.Number!.Value),
            [Achievement2026.WhatAreYouDoingUpHere] = did => new AchievementProof.WhatAreYouDoingUpHere(did.Chart!.Id),
            [Achievement2026.StairwayToHeaven] = did =>
                new AchievementProof.StairwayToHeaven(did.Chart!.Level, did.Chart.Level + did.Number!.Value - 1),
            [Achievement2026.TheLongWayToAMillion] = did =>
                new AchievementProof.TheLongWayToAMillion(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.Completionist] = did => new AchievementProof.Completionist(did.Folder!.Value.Type,
                did.Folder.Value.Level, did.Number!.Value, did.Of!.Value),
            [Achievement2026.HowLowCanYouGo] = did => new AchievementProof.HowLowCanYouGo(did.Chart!.Id, did.Score!.Value),
            [Achievement2026.HowIsThatAPass] = did => new AchievementProof.HowIsThatAPass(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.RoundEleven] = did => new AchievementProof.RoundEleven(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.SpecialSnowflake] = did => new AchievementProof.SpecialSnowflake(did.Title!.Value, did.ShareOfThemAll()),
            [Achievement2026.TheWholeSongAndDance] = did =>
                new AchievementProof.TheWholeSongAndDance(did.Number!.Value, did.Chart!.Id),
            [Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge] = _ =>
                new AchievementProof.IPlayed1948D29AndAllIGotWasThisLousyBadge(),
            [Achievement2026.YouKnowPumpItUpDoesntDoLampsRight] = did =>
                new AchievementProof.YouKnowPumpItUpDoesntDoLampsRight(did.Folder!.Value.Type, did.Folder.Value.Level,
                    did.Number!.Value, did.Of!.Value),
            [Achievement2026.NoArrowLeftBehind] = did => new AchievementProof.NoArrowLeftBehind(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.FirstThroughTheWall] = did =>
                new AchievementProof.FirstThroughTheWall(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.GrandMashter] = did => new AchievementProof.GrandMashter(did.Number!.Value),
            [Achievement2026.BigFeetOrInjuredBack] = did =>
                new AchievementProof.BigFeetOrInjuredBack(did.Score!.Value, did.Chart!.Id),
            [Achievement2026.Twinsies] = did => new AchievementProof.Twinsies(did.Score!.Value, did.Chart!.Id),
            [Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs] = did =>
                new AchievementProof.SeriouslyLeaveSomeTitlesForTheRestOfUs(did.ShareOfThemAll()),
            [Achievement2026.PerfectCouple] = did => new AchievementProof.PerfectCouple(did.Chart!.Id),
            [Achievement2026.NowYouCanPlayTheGame] = did => new AchievementProof.NowYouCanPlayTheGame(did.Chart!.Id),
            [Achievement2026.HandHolders] = _ => new AchievementProof.HandHolders(),
            [Achievement2026.TheFullReportCard] = _ => new AchievementProof.TheFullReportCard()
        };

    private static readonly IReadOnlyDictionary<Achievement2026, Func<Deed, AchievementProof>> OnTheirOwnPageAlone =
        new Dictionary<Achievement2026, Func<Deed, AchievementProof>>
        {
            [Achievement2026.AndStayDown] = did => new AchievementProof.AndStayDown(did.Chart!.Id, did.Number!.Value),
            [Achievement2026.ACoolMillion] = did => new AchievementProof.ACoolMillion(did.Chart!.Id),
            [Achievement2026.AnyDayNow] = did => new AchievementProof.AnyDayNow(did.Chart!.Id, did.Number!.Value, did.Score!.Value),
            [Achievement2026.ClearlyHasFriends] = did => new AchievementProof.ClearlyHasFriends(did.Number!.Value, did.Of!.Value),
            [Achievement2026.FriendshipIsMagic] = did => new AchievementProof.FriendshipIsMagic(did.Number!.Value, did.Of!.Value),
            [Achievement2026.TechnicallyNumberOneInTheWorld] = did =>
                new AchievementProof.TechnicallyNumberOneInTheWorld(did.Chart!.Id)
        };

    public static AchievementProof? ProofOf(Achievement2026 achievement, Deed did)
    {
        return All.TryGetValue(achievement, out var proof) ? proof(did) : null;
    }

    public static AchievementProof? WhatTheyDid(Achievement2026 achievement, Deed did)
    {
        return OnTheirOwnPageAlone.TryGetValue(achievement, out var proof) ? proof(did) : ProofOf(achievement, did);
    }
}
