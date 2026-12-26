using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class TheDoors(Lines lines, Told told)
{
    private const int DoorsToTell = 2;
    private const int SessionsOfASong = 3;
    private const int SessionsToBlameAnybodyFor = 3;
    private const int PlaysOfAnArtist = 10;
    private const int SongsOfAnArtist = 3;
    private const double TimesOfAStepArtist = 2;
    private const double TimesOfASongArtist = 2.5;
    private const int RematchesToTell = 10;
    private const int SongsOfAPartner = 5;
    private const int GoodPlace = 50;
    private const int DatedPlaysToTell = 30;
    private const double HoursThere = 3;
    private const double HoursOfSongs = 1;
    private const double HoursBesides = 1;
    private const int HeldByNotMany = 160;
    private const int ChartsOnThreeMixes = 5;
    private const int CoOpsOnPhoenix = 5;

    private static readonly TimeSpan TheLastSong = TimeSpan.FromSeconds(150);

    private readonly ChartsOfTheYear _charts = lines.Year.Year.Crowd.Charts;
    private readonly PlayerOnMix _player = lines.Year.Phoenix2;
    private readonly PlayersYear _year = lines.Year.Year;

    public MoreSlide? Open()
    {
        var doors = new Func<MoreDoor?>[]
        {
            HardestPass, StuckInYourFeet, BlameAndThank, YourLoveLife, YouVersusTheOldYou, DancePartner, WorldFamous,
            WhereTheTimeWent, WhatYouPulledOff, MoreThanMost, OwesYouOne, ThirdCabinet, WhosGotPlayer2, AnyDayNow
        }.Select(door => door()).OfType<MoreDoor>().ToArray();
        return doors.Length >= DoorsToTell ? new MoreSlide(doors) : null;
    }

    private MoreDoor? HardestPass()
    {
        if (lines.HardestPass() is not { Proof: PlainProof.HardestPass, Chart: { } hardest } || told.HasTheirHardestPass
            || (lines.What is WhatHappened.TheBreakthrough { Now: var now } && now == hardest.Level))
            return null;

        return _player.PassedCharts.Values
            .Where(passed => passed.Chart.IsASingleOrDouble() && passed.Chart.Level == hardest.Level && passed.BestScore != null
                && !told.Has(passed.Chart.Song))
            .OrderByDescending(passed => passed.BestScore).ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal)
            .Select(passed => new MoreDoor.HardestPass(passed.Chart.Id, passed.BestScore!.Value)
                { OfTheOtherType = BehindTheDoors.TheHardestOfTheOtherType(_player, passed.Chart.Type) }).FirstOrDefault();
    }

    private MoreDoor? StuckInYourFeet()
    {
        var songs = InTheMostSessions.Songs(_player);
        var most = songs.FirstOrDefault(song => !told.Has(song.Song));
        return most.Sessions >= SessionsOfASong
            ? new MoreDoor.StuckInYourFeet(Tell(most.Song), most.Sessions)
            {
                OtherSongs = BehindTheDoors.SongsTheyCameBackTo(songs, most.Song, _charts), Charts = BehindTheDoors.TheUsual(_player),
                Months = BehindTheDoors.TheSongOfEachMonth(_player, _charts)
            }
            : null;
    }

    private MoreDoor? BlameAndThank()
    {
        Name? StepCredit(Chart chart) => chart.StepArtist;
        Name? SongCredit(Chart chart) => chart.Song.Artist;
        var above = AboveEverybody(ArtistsPlayed.OfSteps(_year), TimesOfAStepArtist);
        var step = above?.Artist.ToString()
            ?? InTheMostSessions.Makers(_player, _charts.StepArtistsOf).Select(artist => artist.Artist.ToString()).FirstOrDefault();
        var song = InTheMostSessions.Credits(_player, SongCredit).Select(credit => credit.Credit.ToString())
            .FirstOrDefault(artist => !told.HasArtist(artist));
        if (step == null || song == null || _player.Sessions.Count < SessionsToBlameAnybodyFor) return null;

        told.AddArtist(song);
        return new MoreDoor.BlameAndThankThesePeople(step, song)
        {
            TimesTheUsual = above?.TimesTheUsual, Sessions = _player.Sessions.Count,
            StepArtists = BehindTheDoors.TheFirstArtistsWith(step, _player, _charts.StepArtistsOf, StepCredit),
            SongArtists = BehindTheDoors.TheFirstArtistsWith(song, _player, chart => _charts.ArtistsOf(chart.Song), SongCredit)
        };
    }

    private MoreDoor? YourLoveLife()
    {
        var songs = LoveLife.Of(_player, told);
        return songs.Count == 0
            ? null
            : new MoreDoor.YourLoveLife(songs.Select(song => new SongInYourLife(song.Part, Tell(song.Song.Name))
            {
                Plays = song.Song.Plays, Passes = song.Song.Passes, Sessions = song.Song.Sessions, FirstDay = song.Song.FirstDay,
                LastDay = song.Song.LastDay
            }).ToArray());
    }

    private MoreDoor? YouVersusTheOldYou()
    {
        var won = lines.Year.RematchesWon;
        return _year.HasFiftyPlays && won.All >= RematchesToTell
            && lines.What.Kind is not (KindOfYear2026.TheUpgrade or KindOfYear2026.TheRebuild)
                ? new MoreDoor.YouVersusTheOldYou(won.All, won.TheRest.Part, won.Part)
                {
                    BeatenByTheMost = BehindTheDoors.BeatenByTheMost(lines.Year.Rematches),
                    StillStanding = BehindTheDoors.StillStanding(lines.Year.Rematches)
                }
                : null;
    }

    private MoreDoor? DancePartner()
    {
        return IsTold(Badge2026.EverybodysPlayerTwo) || IsTold(Badge2026.JoinedAtTheBar)
            || WhoTheyPlayWith.TheirPartner(_year) is not { Songs: >= SongsOfAPartner } partner
                ? null
                : new MoreDoor.DancePartner(partner.Person, partner.Songs, partner.Nights).With(_year);
    }

    private MoreDoor? WorldFamous()
    {
        if (told.HasTheirPlaceInTheWorld) return null;

        return lines.PlacesInTheWorld(GoodPlace).Where(place => !told.Has(place.Chart.Song)).Take(1)
            .Select(place => new MoreDoor.WorldFamous(place.Place.Place, Tell(place.Chart))).FirstOrDefault();
    }

    private MoreDoor? WhereTheTimeWent()
    {
        if (!_year.HasDatesOnMostPlays || _player.DatedPlays.Count < DatedPlaysToTell) return null;

        var there = HoursOf(_player.Sessions.Select(session => session[^1].At - session[0].At + TheLastSong));
        var songs = HoursOf(_player.DatedPlays.Select(play => play.Chart.Song.Duration));
        return there >= HoursThere && songs >= HoursOfSongs && there - songs >= HoursBesides
            ? new MoreDoor.WhereTheTimeWent((int)Math.Round(there), (int)Math.Round(songs))
                { MinutesAtTheArcade = (int)(there * 60), MinutesOfSongs = (int)(songs * 60) }
            : null;
    }

    private MoreDoor? WhatYouPulledOff()
    {
        var line = lines.AchievementsFromTheRarest(HeldByNotMany, told)
            .FirstOrDefault(line => line.Chart == null || !told.Has(line.Chart.Song));
        if (line == null) return null;

        told.Add(line.Chart?.Song);
        told.Add(line.Achievement!.Value);
        return new MoreDoor.WhatYouPulledOff((AchievementProof)line.Proof);
    }

    private MoreDoor? MoreThanMost()
    {
        if (IsTold(Badge2026.FanClubPresident)) return null;

        return AboveEverybody(ArtistsPlayed.OfSongs(_year).Where(artist => !told.HasArtist(artist.Artist.ToString())),
            TimesOfASongArtist) is { } artist
            ? new MoreDoor.MoreThanMost(artist.Artist.ToString(), artist.TimesTheUsual)
            {
                IsFanClubPresident = _year.Holds(Badge2026.FanClubPresident),
                Plays = _player.DatedPlays.Count(play => _charts.ArtistsOf(play.Chart.Song).Contains(artist.Artist)),
                Songs = BehindTheDoors.SongsBy(artist.Artist, _year)
            }
            : null;
    }

    private MoreDoor? OwesYouOne()
    {
        return _player.Plays.Where(play => !play.IsBroken && play.Judgements is { Misses: 1, Bads: 0 }
                && play.Chart.NoteCount != null && !told.Has(play.Chart.Song))
            .OrderByDescending(pass => pass.Chart.NoteCount).ThenBy(pass => pass.Chart.FullName(), StringComparer.Ordinal)
            .Take(1).Select(pass => new MoreDoor.OwesYouOne(Tell(pass.Chart), pass.Chart.NoteCount!.Value) { Score = pass.Score })
            .FirstOrDefault();
    }

    private MoreDoor? ThirdCabinet()
    {
        var charts = _year.Player.Scores.OlderMixes.Where(record => record is { Mix: MixEnum.XX, IsBroken: false })
            .Select(record => record.ChartId).Distinct()
            .Where(chart => _player.PassedCharts.ContainsKey(chart) && lines.Year.Phoenix.PassedCharts.ContainsKey(chart)).ToArray();
        return charts.Length >= ChartsOnThreeMixes
            ? new MoreDoor.ThirdCabinetsTheCharm(charts.Length) { Best = BehindTheDoors.TheBestOf(charts, lines.Year.Phoenix, _player) }
            : null;
    }

    private MoreDoor? WhosGotPlayer2()
    {
        var coOps = lines.Year.Phoenix.PassedCharts.Values.Count(passed => TheirCoOps.IsACoOp(passed.Chart));
        return coOps >= CoOpsOnPhoenix && !told.HasTheirCoOps && !IsTold(Badge2026.WhosGotPlayer2)
            ? new MoreDoor.WhosGotPlayer2(coOps)
            {
                PassedOnPhoenix2ByPlayers = TheirCoOps.ByPlayers(_player.PassedCharts.Values.Select(passed => passed.Chart)
                    .Where(TheirCoOps.IsACoOp))
            }
            : null;
    }

    private MoreDoor? AnyDayNow()
    {
        return ScoresAndPlates.AlmostPerfectCharts(_year).Where(chart => !told.Has(chart.Chart!.Song)).Take(1)
            .Select(chart => new MoreDoor.AnyDayNow(Tell(chart.Chart!), chart.Number!.Value) { Best = chart.Score!.Value }).FirstOrDefault();
    }

    private static double HoursOf(IEnumerable<TimeSpan> times)
    {
        return new TimeSpan(times.Sum(time => time.Ticks)).TotalHours;
    }

    private bool IsTold(Badge2026 badge)
    {
        return told.Badges.Contains(badge) || lines.Type?.Behind == badge;
    }

    private ArtistPlayed? AboveEverybody(IEnumerable<ArtistPlayed> artists, double timesTheUsual)
    {
        return _year.HasFiftyPlays
            ? artists.Where(artist => artist is { Charts: >= PlaysOfAnArtist, Songs: >= SongsOfAnArtist }
                && artist.TimesTheUsual >= timesTheUsual).FurthestAboveEverybody()
            : null;
    }

    private Guid Tell(Chart chart)
    {
        told.Add(chart.Song);
        return chart.Id;
    }

    private Guid Tell(Name song)
    {
        return Tell(_charts.AChartOf(song));
    }
}
