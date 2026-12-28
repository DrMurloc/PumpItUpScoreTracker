using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record AchievementProof : Proof
{
    public abstract record OnAChart(Guid ChartId) : AchievementProof;

    public sealed record IllBeBack(Guid ChartId, int DaysLater) : OnAChart(ChartId);

    public sealed record OneSingleGreat(Guid ChartId) : OnAChart(ChartId);

    public sealed record FullDiscography(string Artist, int Songs) : AchievementProof;

    public sealed record WhatsEveryoneComplainingAbout(Guid ChartId, int OthersWhoDid, int Others) : OnAChart(ChartId);

    public sealed record TacoCat(int Score, Guid ChartId) : OnAChart(ChartId);

    public sealed record TenNotesFromHome(Guid ChartId, int NotesLeft) : OnAChart(ChartId);

    public sealed record OkayNowICanGoHome(Guid ChartId, int Fails) : OnAChart(ChartId);

    public sealed record TitleHunter(double Titles) : AchievementProof;

    public sealed record NewShoes(int BeatenScores) : AchievementProof;

    public sealed record WhatAreYouDoingUpHere(Guid ChartId) : OnAChart(ChartId);

    public sealed record StairwayToHeaven(int From, int To) : AchievementProof;

    public sealed record TheLongWayToAMillion(Guid ChartId, int Tries) : OnAChart(ChartId);

    public sealed record Completionist(ChartType Type, int Level, int Passed, int Charts) : AchievementProof;

    public sealed record HowLowCanYouGo(Guid ChartId, int Score) : OnAChart(ChartId);

    public sealed record HowIsThatAPass(Guid ChartId, int Misses) : OnAChart(ChartId);

    public sealed record RoundEleven(Guid ChartId, int Fails) : OnAChart(ChartId);

    public sealed record SpecialSnowflake(string Title, double Players) : AchievementProof;

    public sealed record TheWholeSongAndDance(int Charts, Guid ChartOfTheSongId) : AchievementProof;

    public sealed record IPlayed1948D29AndAllIGotWasThisLousyBadge : AchievementProof;

    public sealed record YouKnowPumpItUpDoesntDoLampsRight(ChartType Type, int Level, int Passed, int Charts)
        : AchievementProof;

    public sealed record NoArrowLeftBehind(Guid ChartId, int Bads) : OnAChart(ChartId);

    public sealed record FirstThroughTheWall(Guid ChartId, int FailedBefore) : OnAChart(ChartId);

    public sealed record GrandMashter(int Charts) : AchievementProof;

    public sealed record BigFeetOrInjuredBack(int Score, Guid ChartId) : OnAChart(ChartId);

    public sealed record Twinsies(int Score, Guid ChartId) : OnAChart(ChartId);

    public sealed record SeriouslyLeaveSomeTitlesForTheRestOfUs(double Titles) : AchievementProof;

    public sealed record PerfectCouple(Guid ChartId) : OnAChart(ChartId);

    public sealed record NowYouCanPlayTheGame(Guid ChartId) : OnAChart(ChartId);

    public sealed record HandHolders(Guid ChartId) : OnAChart(ChartId);

    public sealed record TheFullReportCard : AchievementProof;

    public sealed record AndStayDown(Guid ChartId, int Fails) : OnAChart(ChartId);

    public sealed record ACoolMillion(Guid ChartId) : OnAChart(ChartId);

    public sealed record AnyDayNow(Guid ChartId, int Plays, int Best) : OnAChart(ChartId);

    public sealed record ClearlyHasFriends(int CoOps, int OfCoOps) : AchievementProof;

    public sealed record FriendshipIsMagic(int CoOps, int OfCoOps) : AchievementProof;

    public sealed record TechnicallyNumberOneInTheWorld(Guid ChartId) : OnAChart(ChartId);

    public sealed record TheLastStand(Guid ChartId) : OnAChart(ChartId);

    public sealed record OneSmallStep(Guid ChartId) : OnAChart(ChartId);
}
