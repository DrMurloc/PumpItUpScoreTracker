namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoreSlide(IReadOnlyList<MoreDoor> Doors);

[ExcludeFromCodeCoverage]
public abstract record MoreDoor
{
    public sealed record HardestPass(Guid ChartId, int Score) : MoreDoor;

    public sealed record StuckInYourFeet(Guid ChartOfTheSongId, int Sessions) : MoreDoor;

    public sealed record BlameAndThankThesePeople(string StepArtist, string SongArtist) : MoreDoor;

    public sealed record YourLoveLife(IReadOnlyList<SongInYourLife> Songs) : MoreDoor;

    public sealed record YouVersusTheOldYou(int Charts, int WonByTheOldYou, int WonByTheNewYou) : MoreDoor;

    public sealed record DancePartner(Guid PersonId, int Songs, int Nights) : MoreDoor;

    public sealed record WorldFamous(int Place, Guid ChartId) : MoreDoor;

    public sealed record WhereTheTimeWent(int HoursAtTheArcade, int HoursOfSongs) : MoreDoor;

    public sealed record WhatYouPulledOff(AchievementProof Proof) : MoreDoor;

    public sealed record MoreThanMost(string Artist, double TimesTheUsual) : MoreDoor
    {
        public bool IsFanClubPresident { get; init; }
    }

    public sealed record OwesYouOne(Guid ChartId, int Notes) : MoreDoor;

    public sealed record ThirdCabinetsTheCharm(int Charts) : MoreDoor;

    public sealed record WhosGotPlayer2(int CoOpsOnPhoenix) : MoreDoor;

    public sealed record AnyDayNow(Guid ChartId, int Plays) : MoreDoor;
}

[ExcludeFromCodeCoverage]
public sealed record SongInYourLife(PartInYourLife Part, Guid ChartOfTheSongId);

public enum PartInYourLife
{
    ItsComplicated,
    TheEx,
    NewCrush,
    TheFling
}
