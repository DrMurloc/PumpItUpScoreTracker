using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record AchievementProof : Proof
{
    public sealed record IllBeBack(Guid ChartId, int DaysLater) : AchievementProof;

    public sealed record OneSingleGreat(Guid ChartId) : AchievementProof;

    public sealed record FullDiscography(string Artist, int Songs) : AchievementProof;

    public sealed record WhatsEveryoneComplainingAbout(Guid ChartId, int OthersWhoDid, int Others) : AchievementProof;

    public sealed record TacoCat(int Score, Guid ChartId) : AchievementProof;

    public sealed record TenNotesFromHome(Guid ChartId, int NotesLeft) : AchievementProof;

    public sealed record OkayNowICanGoHome(Guid ChartId, int Fails) : AchievementProof;

    public sealed record TitleHunter(double Titles) : AchievementProof;

    public sealed record NewShoes(int BeatenScores) : AchievementProof;

    public sealed record WhatAreYouDoingUpHere(Guid ChartId) : AchievementProof;

    public sealed record StairwayToHeaven(int From, int To) : AchievementProof;

    public sealed record TheLongWayToAMillion(Guid ChartId, int Tries) : AchievementProof;

    public sealed record Completionist(ChartType Type, int Level, int Passed, int Charts) : AchievementProof;

    public sealed record HowLowCanYouGo(Guid ChartId, int Score) : AchievementProof;

    public sealed record HowIsThatAPass(Guid ChartId, int Misses) : AchievementProof;

    public sealed record RoundEleven(Guid ChartId, int Fails) : AchievementProof;

    public sealed record SpecialSnowflake(string Title, double Players) : AchievementProof;

    public sealed record TheWholeSongAndDance(int Charts, Guid ChartOfTheSongId) : AchievementProof;

    public sealed record IPlayed1948D29AndAllIGotWasThisLousyBadge : AchievementProof;

    public sealed record YouKnowPumpItUpDoesntDoLampsRight(ChartType Type, int Level, int Passed, int Charts)
        : AchievementProof;

    public sealed record NoArrowLeftBehind(Guid ChartId, int Bads) : AchievementProof;

    public sealed record FirstThroughTheWall(Guid ChartId, int FailedBefore) : AchievementProof;

    public sealed record GrandMashter(int Charts) : AchievementProof;

    public sealed record BigFeetOrInjuredBack(int Score, Guid ChartId) : AchievementProof;

    public sealed record Twinsies(int Score, Guid ChartId) : AchievementProof;

    public sealed record SeriouslyLeaveSomeTitlesForTheRestOfUs(double Titles) : AchievementProof;

    public sealed record PerfectCouple(Guid ChartId) : AchievementProof;

    public sealed record NowYouCanPlayTheGame(Guid ChartId) : AchievementProof;

    public sealed record HandHolders : AchievementProof;

    public sealed record TheFullReportCard : AchievementProof;

    public sealed record AndStayDown(Guid ChartId, int Fails) : AchievementProof;

    public sealed record ACoolMillion(Guid ChartId) : AchievementProof;

    public sealed record AnyDayNow(Guid ChartId, int Plays, int Best) : AchievementProof;

    public sealed record ClearlyHasFriends(int CoOps, int OfCoOps) : AchievementProof;

    public sealed record FriendshipIsMagic(int CoOps, int OfCoOps) : AchievementProof;

    public sealed record TechnicallyNumberOneInTheWorld(Guid ChartId) : AchievementProof;
}
