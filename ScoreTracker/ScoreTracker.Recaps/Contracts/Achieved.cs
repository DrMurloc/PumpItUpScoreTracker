namespace ScoreTracker.Recaps.Contracts;

public sealed record Achieved(Guid? ChartId, int? Number, int? Of, int? Score)
{
    public IReadOnlyList<Guid>? InCommunities { get; init; }

    public Achieved ForSomebodyWhoMayRead(IReadOnlyCollection<Guid> communities)
    {
        return InCommunities is { } some && !some.All(communities.Contains)
            ? new Achieved(null, null, null, null) { InCommunities = InCommunities }
            : this;
    }

    public AchievementProof? ProofOf(Achievement2026 achievement)
    {
        var (chart, number, of, score) = (ChartId.GetValueOrDefault(), Number.GetValueOrDefault(), Of.GetValueOrDefault(),
            Score.GetValueOrDefault());
        return achievement switch
        {
            Achievement2026.IllBeBack => new AchievementProof.IllBeBack(chart, number),
            Achievement2026.OneSingleGreat => new AchievementProof.OneSingleGreat(chart),
            Achievement2026.WhatsEveryoneComplainingAbout => new AchievementProof.WhatsEveryoneComplainingAbout(chart, number, of),
            Achievement2026.TacoCat => new AchievementProof.TacoCat(score, chart),
            Achievement2026.TenNotesFromHome => new AchievementProof.TenNotesFromHome(chart, number),
            Achievement2026.OkayNowICanGoHome => new AchievementProof.OkayNowICanGoHome(chart, number),
            Achievement2026.TitleHunter => new AchievementProof.TitleHunter((double)number / of),
            Achievement2026.NewShoes => new AchievementProof.NewShoes(number),
            Achievement2026.WhatAreYouDoingUpHere => new AchievementProof.WhatAreYouDoingUpHere(chart),
            Achievement2026.TheLongWayToAMillion => new AchievementProof.TheLongWayToAMillion(chart, number),
            Achievement2026.HowLowCanYouGo => new AchievementProof.HowLowCanYouGo(chart, score),
            Achievement2026.HowIsThatAPass => new AchievementProof.HowIsThatAPass(chart, number),
            Achievement2026.RoundEleven => new AchievementProof.RoundEleven(chart, number),
            Achievement2026.TheWholeSongAndDance => new AchievementProof.TheWholeSongAndDance(number, chart),
            Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge =>
                new AchievementProof.IPlayed1948D29AndAllIGotWasThisLousyBadge(),
            Achievement2026.NoArrowLeftBehind => new AchievementProof.NoArrowLeftBehind(chart, number),
            Achievement2026.FirstThroughTheWall => new AchievementProof.FirstThroughTheWall(chart, number),
            Achievement2026.GrandMashter => new AchievementProof.GrandMashter(number),
            Achievement2026.BigFeetOrInjuredBack => new AchievementProof.BigFeetOrInjuredBack(score, chart),
            Achievement2026.Twinsies => new AchievementProof.Twinsies(score, chart),
            Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs =>
                new AchievementProof.SeriouslyLeaveSomeTitlesForTheRestOfUs((double)number / of),
            Achievement2026.PerfectCouple => new AchievementProof.PerfectCouple(chart),
            Achievement2026.NowYouCanPlayTheGame => new AchievementProof.NowYouCanPlayTheGame(chart),
            Achievement2026.HandHolders => new AchievementProof.HandHolders(chart),
            Achievement2026.TheFullReportCard => new AchievementProof.TheFullReportCard(),
            Achievement2026.AndStayDown => new AchievementProof.AndStayDown(chart, number),
            Achievement2026.ACoolMillion => new AchievementProof.ACoolMillion(chart),
            Achievement2026.AnyDayNow => new AchievementProof.AnyDayNow(chart, number, score),
            Achievement2026.ClearlyHasFriends => new AchievementProof.ClearlyHasFriends(number, of),
            Achievement2026.FriendshipIsMagic => new AchievementProof.FriendshipIsMagic(number, of),
            Achievement2026.TechnicallyNumberOneInTheWorld => new AchievementProof.TechnicallyNumberOneInTheWorld(chart),
            Achievement2026.TheLastStand => new AchievementProof.TheLastStand(chart),
            Achievement2026.OneSmallStep => new AchievementProof.OneSmallStep(chart),
            _ => null
        };
    }
}
