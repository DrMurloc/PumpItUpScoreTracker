using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoreSlide(IReadOnlyList<MoreDoor> Doors);

[ExcludeFromCodeCoverage]
public abstract record MoreDoor
{
    public sealed record HardestPass(Guid ChartId, int Score) : MoreDoor
    {
        public ScoreOnAChart? OfTheOtherType { get; init; }
    }

    public sealed record StuckInYourFeet(Guid ChartOfTheSongId, int Sessions) : MoreDoor
    {
        public IReadOnlyList<ChartInSessions> OtherSongs { get; init; } = Array.Empty<ChartInSessions>();

        public IReadOnlyList<ChartInSessions> Charts { get; init; } = Array.Empty<ChartInSessions>();

        public IReadOnlyList<SongOfAMonth> Months { get; init; } = Array.Empty<SongOfAMonth>();
    }

    public sealed record BlameAndThankThesePeople(string StepArtist, string SongArtist) : MoreDoor
    {
        public double? TimesTheUsual { get; init; }

        public int Sessions { get; init; }

        public IReadOnlyList<ArtistInSessions> StepArtists { get; init; } = Array.Empty<ArtistInSessions>();

        public IReadOnlyList<ArtistInSessions> SongArtists { get; init; } = Array.Empty<ArtistInSessions>();
    }

    public sealed record YourLoveLife(IReadOnlyList<SongInYourLife> Songs) : MoreDoor;

    public sealed record YouVersusTheOldYou(int Charts, int WonByTheOldYou, int WonByTheNewYou) : MoreDoor
    {
        public IReadOnlyList<ThenAndNow> BeatenByTheMost { get; init; } = Array.Empty<ThenAndNow>();

        public IReadOnlyList<ThenAndNow> StillStanding { get; init; } = Array.Empty<ThenAndNow>();
    }

    public sealed record DancePartner(Guid PersonId, int Songs, int Nights) : MoreDoor
    {
        public IReadOnlyList<Guid> ChartsOfTheSongs { get; init; } = Array.Empty<Guid>();

        public int OnTheSameChart { get; init; }

        public int WonByYou { get; init; }

        public int WonByThem { get; init; }
    }

    public sealed record WorldFamous(int Place, Guid ChartId) : MoreDoor;

    public sealed record WhereTheTimeWent(int HoursAtTheArcade, int HoursOfSongs) : MoreDoor
    {
        public int MinutesAtTheArcade { get; init; }

        public int MinutesOfSongs { get; init; }
    }

    public sealed record WhatYouPulledOff(AchievementProof Proof) : MoreDoor;

    public sealed record MoreThanMost(string Artist, double TimesTheUsual) : MoreDoor
    {
        public bool IsFanClubPresident { get; init; }

        public int Plays { get; init; }

        public IReadOnlyList<ChartInSessions> Songs { get; init; } = Array.Empty<ChartInSessions>();
    }

    public sealed record OwesYouOne(Guid ChartId, int Notes) : MoreDoor
    {
        public int? Score { get; init; }
    }

    public sealed record ThirdCabinetsTheCharm(int Charts) : MoreDoor
    {
        public MixEnum Newest { get; init; } = MixEnum.Phoenix2;

        public IReadOnlyList<ThenAndNow> Best { get; init; } = Array.Empty<ThenAndNow>();
    }

    public sealed record WhosGotPlayer2(int CoOpsOnPhoenix) : MoreDoor
    {
        public IReadOnlyDictionary<int, int> PassedOnPhoenix2ByPlayers { get; init; } = new Dictionary<int, int>();
    }

    public sealed record AnyDayNow(Guid ChartId, int Plays) : MoreDoor
    {
        public int Best { get; init; }
    }
}

[ExcludeFromCodeCoverage]
public sealed record SongInYourLife(PartInYourLife Part, Guid ChartOfTheSongId)
{
    public int Plays { get; init; }

    public int Passes { get; init; }

    public int Sessions { get; init; }

    public DateOnly FirstDay { get; init; }

    public DateOnly LastDay { get; init; }
}

public enum PartInYourLife
{
    ItsComplicated,
    TheEx,
    NewCrush,
    TheFling
}

[ExcludeFromCodeCoverage]
public sealed record ScoreOnAChart(Guid ChartId, int Score);

[ExcludeFromCodeCoverage]
public sealed record ChartInSessions(Guid ChartId, int Sessions);

[ExcludeFromCodeCoverage]
public sealed record ArtistInSessions(string Artist, int Sessions);

[ExcludeFromCodeCoverage]
public sealed record SongOfAMonth(int Month, Guid ChartOfTheSongId);

[ExcludeFromCodeCoverage]
public sealed record ThenAndNow(Guid ChartId, int? Then, int? Now);
