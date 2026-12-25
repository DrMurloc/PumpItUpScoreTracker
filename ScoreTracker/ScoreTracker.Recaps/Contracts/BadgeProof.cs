using System.Text.Json.Serialization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record BadgeProof([property: JsonIgnore] Badge2026 Badge) : Proof
{
    public sealed record PumpMashter(double TimesTheBads, double TimesTheMisses) : BadgeProof(Badge2026.PumpMashter);

    public sealed record LeftItOnRead(double Misses, double EverybodyElse) : BadgeProof(Badge2026.LeftItOnRead);

    public sealed record ItsCalledGreatForAReason(double Greats, double EverybodyElse)
        : BadgeProof(Badge2026.ItsCalledGreatForAReason);

    public sealed record SightreadOrSecretPractice(int PointsAbove) : BadgeProof(Badge2026.SightreadOrSecretPractice);

    public sealed record RoughGameGoodTime(PhoenixLetterGrade UsualGrade) : BadgeProof(Badge2026.RoughGameGoodTime);

    public sealed record GoesDownSwinging(int LostRuns, double TimesTheGoodsAndBads)
        : BadgeProof(Badge2026.GoesDownSwinging);

    public sealed record EyesBiggerThanYourFeet(int Breaks, int Plays) : BadgeProof(Badge2026.EyesBiggerThanYourFeet);

    public sealed record IfAtFirstYouDontSss(int StoppedRuns, PhoenixLetterGrade? Goal)
        : BadgeProof(Badge2026.IfAtFirstYouDontSss);

    public sealed record ExitStageBreak(int WalkOffs, int LostRuns) : BadgeProof(Badge2026.ExitStageBreak);

    public sealed record DoYouWorkHere(int Days, int OfDays) : BadgeProof(Badge2026.DoYouWorkHere);

    public sealed record CantItsThursday(IReadOnlyList<SetDay> Days) : BadgeProof(Badge2026.CantItsThursday);

    public sealed record AWildNameAppeared(int LongestWaitInDays) : BadgeProof(Badge2026.AWildNameAppeared);

    public sealed record JustOneCredit(int UsualMinutes, int Songs) : BadgeProof(Badge2026.JustOneCredit);

    public sealed record SirWereClosing(int UsualMinutes, int LongestMinutes) : BadgeProof(Badge2026.SirWereClosing);

    public sealed record StretchFirst(double LevelsBelow) : BadgeProof(Badge2026.StretchFirst);

    public sealed record TheNationalAnthem(Guid ChartOfTheSongId, int Opened, int Sessions)
        : BadgeProof(Badge2026.TheNationalAnthem);

    public sealed record BestTwoOutOfThree(int SameChart, int Fails, double MostPeople)
        : BadgeProof(Badge2026.BestTwoOutOfThree);

    public sealed record ThatOneDidntCount(int SameChart, int Passes, double MostPeople)
        : BadgeProof(Badge2026.ThatOneDidntCount);

    public sealed record TheUsualPlease(double OldFavorites) : BadgeProof(Badge2026.TheUsualPlease);

    public sealed record NoSecondDates(double NewCharts) : BadgeProof(Badge2026.NoSecondDates);

    public sealed record ThisIsntOver(int WentBack, int ChartsThatWon) : BadgeProof(Badge2026.ThisIsntOver);

    public sealed record NewSongSmell(int NewSongs, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.NewSongSmell);

    public sealed record BanYaRaisedYouRight(int OldSongs, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.BanYaRaisedYouRight);

    public sealed record WillDanceForTitles(int TitleCharts, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.WillDanceForTitles);

    public sealed record MainDancer(int KPop, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.MainDancer);

    public sealed record PlacesToBe(int ShortCuts, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.PlacesToBe);

    public sealed record AreWeThereYet(int LongSongs, int Plays, double MostPeople, bool OnlyDated)
        : BadgeProof(Badge2026.AreWeThereYet);

    public sealed record WhatsTheOtherPadFor(int Doubles, int Plays) : BadgeProof(Badge2026.WhatsTheOtherPadFor);

    public sealed record IPaidForTheWholeStage(int Singles, int Plays) : BadgeProof(Badge2026.IPaidForTheWholeStage);

    public sealed record WhosGotPlayer2(int CoOps, int Plays) : BadgeProof(Badge2026.WhosGotPlayer2);

    public sealed record OneFolderAtATime(ChartType Type, int Level, int Charts, int OfCharts)
        : BadgeProof(Badge2026.OneFolderAtATime);

    public sealed record TheWholeBuffet(ChartType Type, int Lowest, int Highest)
        : BadgeProof(Badge2026.TheWholeBuffet);

    public sealed record ButDoesItCount(int CouldHaveCounted, int Plays) : BadgeProof(Badge2026.ButDoesItCount);

    public sealed record PumbilityNeverHeardOfHer(int CouldNotHaveCounted, int Plays)
        : BadgeProof(Badge2026.PumbilityNeverHeardOfHer);

    public sealed record BeforeItWasCool(int SkippedCharts, int Charts, double MostPeople)
        : BadgeProof(Badge2026.BeforeItWasCool);

    public sealed record EasyModeIsRightThere(int HardmodeCharts, int Charts, double MostPeople)
        : BadgeProof(Badge2026.EasyModeIsRightThere);

    public sealed record IsItMondayYet(int Weeks, int OfWeeks) : BadgeProof(Badge2026.IsItMondayYet)
    {
        public bool TellsItsWeeks()
        {
            return Weeks > 0 && Weeks * 2 >= OfWeeks;
        }
    }

    public sealed record FanClubPresident(string Artist, double TimesTheUsual) : BadgeProof(Badge2026.FanClubPresident);

    public sealed record EverybodysPlayerTwo(int People) : BadgeProof(Badge2026.EverybodysPlayerTwo);

    public sealed record JoinedAtTheBar(double Together) : BadgeProof(Badge2026.JoinedAtTheBar);

    public sealed record FeetFirst(int Charts, int FeetWon) : BadgeProof(Badge2026.FeetFirst);

    public sealed record LookNoFeet(int Charts, int HandsWon) : BadgeProof(Badge2026.LookNoFeet);
}

[ExcludeFromCodeCoverage]
public sealed record SetDay(int Played, int Of, DayOfWeek Day);
