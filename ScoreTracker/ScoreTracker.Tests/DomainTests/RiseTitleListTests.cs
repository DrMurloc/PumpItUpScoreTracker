using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Models.Titles.Rise;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RiseTitleListTests
{
    private static readonly RiseTitleList List = new();

    private static Chart Mix(RiseSkillTitle title, bool isGhost = true)
    {
        var chart = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName(title.SongName).WithType(title.Type)
            .WithLevel(title.Level);
        return isGhost ? chart.AsGhost() : chart;
    }

    private static RecordedPhoenixScore Pass(Chart chart, int score = 720_000, bool isBroken = false) =>
        new(chart.Id, PhoenixScore.From(score), null, isBroken, DateTimeOffset.MinValue);

    private static IReadOnlyDictionary<string, PhoenixTitleProgress> Progress(params (Chart Chart, bool Broken)[] played) =>
        List.BuildProgress(played.ToDictionary(p => p.Chart.Id, p => p.Chart),
                played.Select(p => Pass(p.Chart, isBroken: p.Broken)), new HashSet<Name>())
            .ToDictionary(p => p.Title.Name.ToString());

    private static RiseSkillTitle Rung(string name) => (RiseSkillTitle)List.GetTitleByName(name);

    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public void TheListIsTheLaddersAndTheSkillTracks()
    {
        var titles = List.BuildList().ToArray();

        Assert.Equal(206, titles.Length);
        Assert.Equal(70, titles.OfType<Phoenix2PumbilityTitle>().Count());
        Assert.Equal(125, titles.OfType<RiseSkillTitle>().Count());
        Assert.Equal(206, titles.Select(t => t.Name).Distinct().Count());
        Assert.Equal(125, titles.OfType<RiseSkillTitle>().Select(t => t.Description).Distinct().Count());
    }

    [Theory]
    [InlineData("RUN & STAIR S", 15, "Pumpnia: Final Approach S13", "Gamma Spectrum S24")]
    [InlineData("DRILL & JACK S", 15, "Guitar Reverie S13", "Aragami's Puppet Theater S25")]
    [InlineData("BRACKET & JUMP S", 15, "Supernova Gambit S14", "Severed Strings S25")]
    [InlineData("LONGNOTE S", 15, "Siege of the Moon Palace S14", "Gamma Dynamo S24")]
    [InlineData("MIX S", 15, "Release S13", "Return to 1948 S26")]
    [InlineData("RUN & STAIR HD", 10, "Alice's Waypoint HD14", "Godchaser HD26")]
    [InlineData("DRILL & JACK HD", 10, "Watchers of the Moon Palace HD14", "Puppet Myth HD26")]
    [InlineData("BRACKET & JUMP HD", 10, "Frequency of Misfortune HD15", "Reborn in A HD26")]
    [InlineData("LONGNOTE HD", 10, "Baroque Halloween HD14", "Origin of Gamma HD26")]
    [InlineData("MIX HD", 10, "Heart of April HD15", "Curtain Fall: 1948 HD28")]
    [Trait("Verifies", "TITLE-023")]
    public void ATrackClimbsItsStagesAndEndsOnItsExpert(string track, int stages, string first, string last)
    {
        var rail = List.BuildList().Where(t => t.Ladder?.ToString() == track).OrderBy(t => t.Rung).ToArray();

        Assert.Equal(Enumerable.Range(1, stages).Select(n => $"[{track}] LV.{n}").Append($"[{track}] EXPERT"),
            rail.Select(t => t.Name.ToString()));
        Assert.Equal($"Clear {first}", rail[0].Description);
        Assert.Equal($"Clear {last}", rail[stages - 1].Description);
        Assert.Equal(stages, rail[stages].CompletionRequired);
    }

    [Fact]
    [Trait("Verifies", "TITLE-023")]
    public void SpecialistStandsOnNoTrackAndAsksForEveryRung()
    {
        var specialist = List.GetTitleByName("SPECIALIST");

        Assert.Null(specialist.Ladder);
        Assert.Equal(125, specialist.CompletionRequired);
    }

    [Fact]
    [Trait("Verifies", "TITLE-002")]
    public void AnyPassEarnsARungAndABreakDoesNot()
    {
        var passed = Mix(Rung("[DRILL & JACK S] LV.1"));
        var broken = Mix(Rung("[DRILL & JACK S] LV.2"));

        var progress = Progress((passed, false), (broken, true));

        Assert.True(progress["[DRILL & JACK S] LV.1"].IsComplete);
        Assert.False(progress["[DRILL & JACK S] LV.2"].IsComplete);
        Assert.Equal(1, progress["[DRILL & JACK S] EXPERT"].CompletionCount);
        Assert.Equal(1, progress["SPECIALIST"].CompletionCount);
    }

    [Fact]
    [Trait("Verifies", "TITLE-002")]
    public void ASongThatSharesAMixsNameEarnsNothing()
    {
        var rung = Rung("[RUN & STAIR S] LV.7");
        var song = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName(rung.SongName).WithType(ChartType.Single)
            .WithLevel(18).Build();

        var progress = Progress((song, false), (Mix(rung, isGhost: false), false));

        Assert.False(progress["[RUN & STAIR S] LV.7"].IsComplete);
    }

    [Fact]
    [Trait("Verifies", "TITLE-002")]
    public void EveryRungHeldEarnsTheTracksExpertAndEveryTrackSpecialist()
    {
        var all = List.BuildList().OfType<RiseSkillTitle>().ToArray();

        var oneTrack = Progress(all.Where(t => t.Category == "MIX HD").Select(t => (Mix(t), false)).ToArray());
        var everything = Progress(all.Select(t => (Mix(t), false)).ToArray());

        Assert.True(oneTrack["[MIX HD] EXPERT"].IsComplete);
        Assert.False(oneTrack["[MIX S] EXPERT"].IsComplete);
        Assert.False(oneTrack["SPECIALIST"].IsComplete);
        Assert.True(everything["SPECIALIST"].IsComplete);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AScoreOnAGhostFeedsNoPumbilityLadder()
    {
        var all = List.BuildList().OfType<RiseSkillTitle>().Select(t => (Mix(t), false)).ToArray();

        var ladders = Progress(all).Values.Where(p => p.Title is Phoenix2PumbilityTitle).ToArray();

        Assert.All(ladders, p => Assert.Equal(0, p.CompletionCount));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AScoreOnAGhostCountsTowardNoFolderTitle()
    {
        var ghost = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).AsGhost().Build();
        var ordinary = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var title = PhoenixTitleList.GetTitleByName("Advanced Lv. 1");
        var fromGhost = new PhoenixTitleProgress(title);
        var fromOrdinary = new PhoenixTitleProgress(title);

        fromGhost.ApplyAttempt(ghost, Pass(ghost, 990_000));
        fromOrdinary.ApplyAttempt(ordinary, Pass(ordinary, 990_000));

        Assert.Equal(0, fromGhost.CompletionCount);
        Assert.True(fromOrdinary.CompletionCount > 0);
    }
}
