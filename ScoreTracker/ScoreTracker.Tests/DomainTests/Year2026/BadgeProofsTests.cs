using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class BadgeProofsTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;
    private static readonly Chart Conflict = ChartOf("Conflict", 17);
    private static readonly Chart KPop = new ChartBuilder().WithSongName("Nxde").WithChannel(Channel.KPop).WithLevel(17).Build();

    private static BadgeProof? ProofOf(Badge2026 badge, RecapPlayer player, double value = .5, params RecapPlayer[] others)
    {
        var crowd = new Crowd(new EverybodyBuilder().With(others).With(player).Build());
        var year = player.Holding(crowd, (badge, value));
        return year.ProofOf(badge, new MostPeople(others.Append(player)
            .Select(one => MostPeople.SharesOf(new PlayersYear(one, crowd))).ToArray()));
    }

    private static RecapPlayer Playing(int plays, int kPop, int undated = 0)
    {
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => i < kPop ? KPop : Conflict).InSessionsOf(40))
            .Played(AMadeUpYear.Plays(undated, _ => Conflict).Select(play => play.WithoutADate()).InSessionsOf(40));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void AShareIsToldBesideTheOneOfThePlayerInTheMiddle()
    {
        var others = new[] { Playing(50, 6), Playing(50, 2), Playing(29, 29) };

        Assert.Equal(new BadgeProof.MainDancer(42, 120, .12, false), ProofOf(Badge2026.MainDancer, Playing(120, 42), .35, others));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-025")]
    [InlineData(30, false)]
    [InlineData(31, true)]
    public void AShareOfDatedPlaysSaysSoWhenManyHaveNoDate(int undated, bool onlyDated)
    {
        Assert.Equal(new BadgeProof.MainDancer(35, 70, .5, onlyDated), ProofOf(Badge2026.MainDancer, Playing(70, 35, undated)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void TheUsualGradeIsThatOfTheMiddleFirstPassNearTheirOwnLevel()
    {
        RecapPlayBuilder Pass(int level, int score, ChartType type = ChartType.Single) =>
            new RecapPlayBuilder().On(ChartOf($"Song {level} {score}", level, type)).Scoring(score);
        var again = ChartOf("Again", 20);

        var player = new RecapPlayerBuilder().AtLevel(20).Played(new[]
        {
            Pass(18, 905_000), Pass(21, 925_000), Pass(18, 962_000, ChartType.Double), new RecapPlayBuilder().On(again).Scoring(921_000),
            new RecapPlayBuilder().On(again).Scoring(999_000), Pass(17, 999_000), Pass(20, 999_000).Failed(), Pass(20, 990_000)
        }.InSessionsOf(9)).Build();

        Assert.Equal(new BadgeProof.RoughGameGoodTime(PhoenixLetterGrade.AA), ProofOf(Badge2026.RoughGameGoodTime, player));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-025")]
    [InlineData(3, 2, PhoenixLetterGrade.SSS)]
    [InlineData(2, 3, null)]
    [InlineData(0, 0, null)]
    public void StoppedRunsNameTheGradeTheyWereForUnlessMostWereForAPlate(int forAGrade, int forAPlate, PhoenixLetterGrade? goal)
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(9, i => ChartOf($"Song {i}", 18)).Select(play => play.Judged()).Select((play, i) =>
            i < forAGrade ? play.Stopped(PhoenixLetterGrade.SSS, PhoenixPlate.PerfectGame)
            : i < forAGrade + forAPlate ? play.Stopped(null, PhoenixPlate.PerfectGame) : play.Stopped()).InSessionsOf(9)).Build();

        Assert.Equal(new BadgeProof.IfAtFirstYouDontSss(9, goal), ProofOf(Badge2026.IfAtFirstYouDontSss, player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void TimesAreToldByTheMiddleSessionAndTheLongestWait()
    {
        var player = new RecapPlayerBuilder().Played(new[] { (0, 5), (2, 11), (21, 30) }.SelectMany(session => AMadeUpYear.Plays(session.Item2, _ => Conflict)
            .InSessionsOf(100, Evening.AddDays(session.Item1)))).Build();

        Assert.Equal(new BadgeProof.JustOneCredit(42, 11), ProofOf(Badge2026.JustOneCredit, player, 42.9));
        Assert.Equal(new BadgeProof.SirWereClosing(171, 118), ProofOf(Badge2026.SirWereClosing, player, 171.2));
        Assert.Equal(new BadgeProof.AWildNameAppeared(19), ProofOf(Badge2026.AWildNameAppeared, player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void FoldersLevelsAndNewChartsAreToldByWhatWasPlayed()
    {
        Chart[] played = [.. AMadeUpYear.Charts(6, 17), .. AMadeUpYear.Charts(4, 17, ChartType.Double), .. AMadeUpYear.Charts(1, 9), .. AMadeUpYear.Charts(1, 3)];
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(24, i => played[i % 12]).InSessionsOf(12))
            .Passed(played.Take(3), mix: MixEnum.Phoenix).Build();
        var neverPlayed = new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(9, 17, song: "Another"), mix: MixEnum.Phoenix);

        Assert.Equal(new BadgeProof.OneFolderAtATime(ChartType.Single, 17, 6, 15), ProofOf(Badge2026.OneFolderAtATime, player, .5, neverPlayed));
        Assert.Equal(new BadgeProof.TheWholeBuffet(ChartType.Single, 3, 17), ProofOf(Badge2026.TheWholeBuffet, player));
        Assert.Equal(new BadgeProof.NoSecondDates(9 / 24.0), ProofOf(Badge2026.NoSecondDates, player));
        Assert.Equal(new BadgeProof.WhatsTheOtherPadFor(8, 24), ProofOf(Badge2026.WhatsTheOtherPadFor, player));
        Assert.Equal(new BadgeProof.IPaidForTheWholeStage(16, 24), ProofOf(Badge2026.IPaidForTheWholeStage, player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void TheWeeksAreKeptAlsoWhenTheyAreTooFewToTell()
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(60, _ => Conflict).InSessionsOf(60)).Build();

        Assert.Equal(new BadgeProof.IsItMondayYet(0, 0), ProofOf(Badge2026.IsItMondayYet, player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-025")]
    public void EveryBadgeAboutPhoenix2ThatIsHeldHasAProof()
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(60, _ => Conflict).InSessionsOf(20)).Build();
        var needsMore = new[]
        {
            Badge2026.PumpMashter, Badge2026.LeftItOnRead, Badge2026.ItsCalledGreatForAReason, Badge2026.SightreadOrSecretPractice,
            Badge2026.RoughGameGoodTime, Badge2026.TheNationalAnthem, Badge2026.TheWholeBuffet, Badge2026.FanClubPresident, Badge2026.NoneOfTheAbove
        };

        Assert.All(Badges.AboutPhoenix2.Except(needsMore), badge => Assert.Equal(badge, ProofOf(badge, player)!.Badge));
    }
}
