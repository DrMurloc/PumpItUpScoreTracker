using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class LoveLifeTests
{
    private static string[] LifeOf(int sessions, params (string Song, int[] Passed, int[] Failed)[] songs)
    {
        return LifeOf(new Told(), sessions, songs);
    }

    private static string[] LifeOf(Told told, int sessions, params (string Song, int[] Passed, int[] Failed)[] songs)
    {
        var plays = Enumerable.Range(1, sessions).SelectMany(session => songs
            .SelectMany(song => Enumerable.Repeat((song.Song, true), song.Passed.Count(on => on == session))
                .Concat(Enumerable.Repeat((song.Song, false), song.Failed.Count(on => on == session))))
            .Append((Song: $"Night {session}", true))
            .Select((play, i) =>
            {
                var run = new RecapPlayBuilder().On(ChartOf(play.Item1, 15)).At(AMadeUpYear.AMondayEvening.AddDays(session).AddMinutes(4 * i));
                return (play.Item2 ? run : run.Failed()).Build();
            }));
        var player = new RecapPlayerBuilder().Played(plays).Build();
        return LoveLife.Of(new PlayersYear(player, new Crowd(new EverybodyBuilder().With(player).Build())), told).Select(song => $"{song.Part}: {song.Song.Name}").ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26-018")]
    public void ASongMissingFromTheLastElevenOfTwentySessionsIsAnEx()
    {
        Assert.Equal(["TheEx: Witch Doctor", "TheFling: Slam"], LifeOf(20, ("Witch Doctor", [2, 5, 9], []), ("Slam", [4, 4, 4], [])));
        Assert.Equal(["TheEx: Witch Doctor", "TheFling: Slam"], LifeOf(20, ("Witch Doctor", [2, 5, 13], []), ("Slam", [4, 4, 4], [])));
        Assert.Empty(LifeOf(20, ("Witch Doctor", [2, 5, 14], []), ("Slam", [4, 4, 4], [])));
        Assert.Empty(LifeOf(8, ("Witch Doctor", [1, 2, 5], []), ("Slam", [4, 4, 4], [])));
    }

    [Fact]
    [Trait("Verifies", "Y26-018")]
    public void ItIsComplicatedWithTheMostPlayedOfTheOnesThatMostlyWin()
    {
        Assert.Equal(["ItsComplicated: Conflict", "TheFling: Slam"], LifeOf(8, ("Conflict", [1, 2], [1, 3, 8]), ("Slam", [4, 4, 4], []),
            ("Napalm", [1, 2, 8], [1, 3, 8, 8])));
        Assert.Empty(LifeOf(8, ("Conflict", [], [3, 3, 3, 3]), ("Vook", [8], [8, 8, 8, 8])));
    }

    [Fact]
    [Trait("Verifies", "Y26-018")]
    public void ANewCrushCameLateAndIsStillThere()
    {
        Assert.Equal(["NewCrush: Bee", "TheFling: Slam"], LifeOf(10, ("Bee", [7, 8], []), ("Slam", [7, 7, 7], [])));
        Assert.Empty(LifeOf(10, ("Bee", [6, 8], []), ("Slam", [7, 7, 7], [])));
        Assert.Empty(LifeOf(20, ("Bee", [14, 17], []), ("Slam", [7, 7, 7], [])));
        Assert.Empty(LifeOf(10, ("Bee", [8, 8], []), ("Slam", [8, 8, 8], [])));
    }

    [Fact]
    [Trait("Verifies", "Y26-018")]
    [Trait("Verifies", "Y26-017")]
    public void EachSongHasOnePartAndATakenOneHasNone()
    {
        var told = new Told();
        told.Add(ChartOf("Slam", 3).Song);

        Assert.Equal(["ItsComplicated: Conflict", "TheEx: Vook"],
            LifeOf(12, ("Conflict", [1], [2, 3, 3, 3]), ("Vook", [1, 2, 3], [])));
        Assert.Empty(LifeOf(told, 20, ("Witch Doctor", [2, 5, 9], []), ("Slam", [4, 4, 4], [])));
        Assert.Empty(LifeOf(3, ("Conflict", [1], [2, 3, 3, 3]), ("Slam", [1, 1, 1], [])));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    public void TheDoorNamesEachSongByAChartOfIt()
    {
        var (vook, slam) = (ChartOf("Vook", 14), ChartOf("Slam", 12));
        var player = new RecapPlayerBuilder().Played(Enumerable.Range(0, 10).SelectMany(day => (day switch
        {
            < 3 => new[] { vook }, 4 => new[] { slam, slam, slam }, _ => AMadeUpYear.Charts(1, 9)
        }).Select(chart => new RecapPlayBuilder().On(chart)).InSessionsOf(9, AMadeUpYear.AMondayEvening.AddDays(day))));

        var life = new AMadeUpDeck().DoorsOf(player, new Told()).OfType<MoreDoor.YourLoveLife>().Single();

        Assert.Equal((PartInYourLife.TheFling, slam.Id), life.Songs.Skip(1).Select(song => (song.Part, song.ChartOfTheSongId)).Single());
    }
}
