using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.Recaps.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RecapWriterTests
{
    private static readonly DateTimeOffset Evening = new(2026, 10, 3, 19, 0, 0, TimeSpan.Zero);

    private readonly Chart _coOp = new ChartBuilder().WithSongName("Canon D").WithType(ChartType.CoOp).WithLevel(5).Build();
    private readonly Chart _d23 = new ChartBuilder().WithSongName("Napalm").WithType(ChartType.Double).WithLevel(23).Build();
    private readonly Chart _s17 = new ChartBuilder().WithSongName("Conflict").WithLevel(17).Build();
    private readonly Chart _s18 = new ChartBuilder().WithSongName("Slam").WithLevel(18).Build();

    private Everybody Everybody(params RecapPlayer[] players)
    {
        return new EverybodyBuilder().WithCharts(_coOp, _d23, _s17, _s18).With(players).Build();
    }

    private static Recap Write(RecapPlayer player, Everybody everybody, params (Badge2026 Badge, bool IsEarned)[] badges)
    {
        return Write(player, everybody, new Dictionary<Achievement2026, Deed>(), badges);
    }

    private static Recap Write(RecapPlayer player, Everybody everybody,
        IReadOnlyDictionary<Achievement2026, Deed> achievements, params (Badge2026 Badge, bool IsEarned)[] badges)
    {
        return Write(player, everybody, achievements, null, badges);
    }

    private static Recap Write(RecapPlayer player, Everybody everybody,
        IReadOnlyDictionary<Achievement2026, Deed> achievements, ChosenType? type,
        params (Badge2026 Badge, bool IsEarned)[] badges)
    {
        var crowd = new Crowd(everybody);
        var others = new Others(everybody, crowd, new Dictionary<Guid, IReadOnlyDictionary<Badge2026, MeasuredBadge>>(),
            AMadeUpYear.InDecember);
        var morning = new Morning(everybody, new Compared(everybody, others, []), []);
        return RecapWriter.Write(new TheirYear(new PlayersYear(player, crowd,
                badges.ToDictionary(badge => badge.Badge, badge => new MeasuredBadge(.5, badge.IsEarned)))),
            new WhoTheyAre(type, new WhatHappened.TheMarathon([])), achievements, morning);
    }

    private PlainFacts FactsOf(RecapPlayer player, params RecapPlayer[] others)
    {
        return Assert.Single(Write(player, Everybody(others.Append(player).ToArray())).Deck.Facts);
    }

    private static IEnumerable<RecapPlayer> Others(int count, Chart passed, int best, MixEnum mix = MixEnum.Phoenix2)
    {
        return Enumerable.Range(0, count).Select(_ => new RecapPlayerBuilder().Passed(passed, best, mix).Build());
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    [Trait("Verifies", "DECK-003")]
    public void TheYearIsCountedInPlaysSessionsDaysAndHours()
    {
        var facts = FactsOf(new RecapPlayerBuilder()
            .Played(_s17, Evening).Played(_s18, Evening.AddMinutes(90)).Played(_s18, Evening.AddHours(6))
            .Played(_d23, Evening.AddDays(3)).Played(_d23, Evening.AddDays(5), false)
            .Passed(_s17).Passed(_s18));

        Assert.Equal(MixEnum.Phoenix2, facts.Mix);
        Assert.Equal((5, 2, 2, 2), (facts.Plays, facts.ChartsPassed, facts.Sessions, facts.Days));
        Assert.Equal((6 * 3600 + 150 + 150) / 3600.0, facts.HoursInSessions, 9);
        Assert.Equal(5 * 2 / 60.0, facts.HoursOfSongs, 9);
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    public void ADayIsThePlayersOwnWhateverDatesItHasInUtcOrOnTheOfficialSitesClock()
    {
        var facts = FactsOf(new RecapPlayerBuilder().Passed(_s17)
            .Played(_s17, DateTimeOffset.Parse("2026-10-04T08:30:00+09:00"))
            .Played(_s17, DateTimeOffset.Parse("2026-10-04T09:30:00+09:00")));

        Assert.Equal((1, 1), (facts.Sessions, facts.Days));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void EachMixIsCountedApart()
    {
        var player = new RecapPlayerBuilder().Played(_s17, Evening).Passed(_s17)
            .Played(_s18, Evening.AddMinutes(4), mix: MixEnum.Phoenix).Passed(_s18, mix: MixEnum.Phoenix)
            .Passed(_d23, mix: MixEnum.Phoenix).Build();

        var facts = Write(player, Everybody(player)).Deck.Facts;

        Assert.Equal(new[] { (MixEnum.Phoenix2, 1, 1), (MixEnum.Phoenix, 1, 2) },
            facts.Select(f => (f.Mix, f.Plays, f.ChartsPassed)));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public void TheHardestPassIsTheHighestLevelThenTheBestScoreAndNeverACoOp()
    {
        var easierLevel = new ChartBuilder().WithSongName("Hyperion").WithType(ChartType.Double).WithLevel(23).Build();

        var hardest = FactsOf(new RecapPlayerBuilder().Passed(_coOp, 1_000_000).Passed(_s18, 1_000_000)
            .Passed(_d23, 910_000).Passed(easierLevel, 905_000)).HardestPass;

        Assert.Equal(new HardestPass(_d23.Id, 23, 910_000), hardest);
        Assert.Null(FactsOf(new RecapPlayerBuilder().Passed(_coOp)).HardestPass);
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    public void OfTwoFirstPlacesTheOneTheFewestShareIsTold()
    {
        var place = FactsOf(new RecapPlayerBuilder().Passed(_s17).Placed(_d23, 1, 314, 24).Placed(_s18, 1)
            .Placed(_s17, 2, 900)).WorldPlace;

        Assert.Equal(new WorldPlace(_s18.Id, 1, 300, 1), place);
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    public void OfFirstPlacesSharedAlikeTheBoardWithTheMostNamesIsTold()
    {
        var place = FactsOf(new RecapPlayerBuilder().Passed(_s17).Placed(_d23, 1, 250, 3).Placed(_s18, 1, 300, 3))
            .WorldPlace;

        Assert.Equal(_s18.Id, place!.ChartId);
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    public void ABetterPlaceComesBeforeABiggerBoard()
    {
        var place = FactsOf(new RecapPlayerBuilder().Passed(_s17).Placed(_d23, 12, 314, 40).Placed(_s18, 11, 100))
            .WorldPlace;

        Assert.Equal((_s18.Id, 11), (place!.ChartId, place.Place));
        Assert.Null(FactsOf(new RecapPlayerBuilder().Passed(_s17)).WorldPlace);
    }

    [Fact]
    [Trait("Verifies", "DECK-012")]
    public void TheChartThatBeatsTheMostPeopleIsTold()
    {
        var ahead = FactsOf(new RecapPlayerBuilder().Passed(_d23, 960_000).Passed(_s17, 980_000),
            Others(12, _d23, 940_000).Concat(Others(85, _s17, 979_999)).ToArray()).AheadOf;

        Assert.Equal(new AheadOf(_s17.Id, 980_000, 85), ahead);
    }

    [Fact]
    [Trait("Verifies", "DECK-012")]
    public void OnlyALowerPassOnTheSameMixIsBehind()
    {
        var ahead = FactsOf(new RecapPlayerBuilder().Passed(_s17, 980_000), Others(3, _s17, 980_000)
            .Concat(Others(2, _s17, 990_000)).Concat(Others(4, _s17, 900_000, MixEnum.Phoenix)).ToArray()).AheadOf;

        Assert.Null(ahead);
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public void ASecondAccountHasARecapAndIsBehindNobody()
    {
        var first = new RecapPlayerBuilder().Passed(_s17, 980_000).Build();
        var second = new RecapPlayerBuilder().Passed(_s17, 900_000).AsSecondAccountOf(first.Id).Build();
        var other = new RecapPlayerBuilder().Passed(_s17, 890_000).Build();
        var everybody = Everybody(second, first, other);

        Assert.True(Write(second, everybody).Summary.IsSecondAccount);
        Assert.Equal(1, Assert.Single(Write(second, everybody).Deck.Facts).AheadOf!.People);
        Assert.Equal(1, Assert.Single(Write(first, everybody).Deck.Facts).AheadOf!.People);
    }

    [Fact]
    [Trait("Verifies", "DECK-012")]
    public void WhereTwoFitAlikeItIsAlwaysTheFirstByName()
    {
        var player = new RecapPlayerBuilder().Passed(_s18, 980_000).Passed(_s17, 980_000).Placed(_s18, 7).Placed(_s17, 7);

        var facts = FactsOf(player, Others(3, _s18, 900_000).Concat(Others(3, _s17, 900_000)).ToArray());

        Assert.Equal((_s17.Id, _s17.Id), (facts.AheadOf!.ChartId, facts.WorldPlace!.ChartId));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void OthersSeeTheBadgesAPlayerHoldsAndNotTheOnesTheyWereOnlyMeasuredFor()
    {
        var player = new RecapPlayerBuilder().Passed(_s17).Build();

        var summary = Write(player, Everybody(player), (Badge2026.MainDancer, true), (Badge2026.PlacesToBe, false),
            (Badge2026.FeetFirst, true)).Summary;

        Assert.Equal(new[] { Badge2026.MainDancer, Badge2026.FeetFirst }, summary.Badges);
    }

    [Fact]
    public void ASavedRecapHoldsIdsNumbersAndLevelsAndNeverANameAPictureOrASentence()
    {
        var player = new RecapPlayerBuilder()
            .Played(_d23, Evening).Passed(_d23, 960_000).Placed(_d23, 1)
            .Played(_s17, Evening, mix: MixEnum.Phoenix).Passed(_s17, null, MixEnum.Phoenix).Build();

        var recap = Write(player, Everybody(Others(4, _d23, 900_000).Append(player).ToArray()),
            new Dictionary<Achievement2026, Deed>
            {
                [Achievement2026.AnyDayNow] = new() { Chart = _s17, Number = 6, Score = 998_100 },
                [Achievement2026.FullDiscography] = new() { Artist = "Doin", Number = 12, Day = new DateOnly(2026, 8, 9) },
                [Achievement2026.SpecialSnowflake] = new() { Title = "[DRILL] EXPERT", Number = 5, Of = 710 }
            }, (Badge2026.EyesBiggerThanYourFeet, true));
        var shared = new RecapShared(5)
        {
            BadgeHolders = new Dictionary<Badge2026, int> { [Badge2026.EyesBiggerThanYourFeet] = 1 },
            AchievementHolders = new Dictionary<Achievement2026, int> { [Achievement2026.AnyDayNow] = 1 }
        };

        var saved = new[] { RecapJson.Write(recap.Summary), RecapJson.Write(recap.Deck), RecapJson.Write(shared) };
        var words = saved.SelectMany(json => WordsIn(JsonDocument.Parse(json).RootElement)).ToArray();
        Assert.Contains(_d23.Id.ToString(), words);
        var ofTheRecap = typeof(RecapDeck).Assembly.GetTypes().Where(type => type.Namespace == typeof(RecapDeck).Namespace)
            .SelectMany(type => type.IsEnum ? Enum.GetNames(type) : [type.Name])
            .Concat(Enum.GetNames<MixEnum>()).Append("Doin").Append("[DRILL] EXPERT").ToHashSet();
        Assert.All(words, word => Assert.True(Guid.TryParse(word, out _) || DateOnly.TryParse(word, out _) || ofTheRecap.Contains(word),
            $"\"{word}\" is no id"));
        Assert.Contains("\"badges\":[\"EyesBiggerThanYourFeet\"]", saved[0]);
        Assert.Contains($"\"achievements\":{{\"AnyDayNow\":{{\"chartId\":\"{_s17.Id}\",\"number\":6,\"score\":998100}},"
                        + "\"FullDiscography\":{\"number\":12},\"SpecialSnowflake\":{\"number\":5,\"of\":710}}", saved[0]);
        Assert.Contains("\"badgeHolders\":{\"EyesBiggerThanYourFeet\":1}", saved[2]);
        Assert.Contains("\"achievementHolders\":{\"AnyDayNow\":1}", saved[2]);
        Assert.Equal(recap.Summary.Achievements, RecapJson.Read<RecapSummary>(saved[0])!.Achievements);
    }

    [Fact]
    public void ASummaryWithEveryBadgeAndEveryAchievementFitsItsColumn()
    {
        var player = new RecapPlayerBuilder().Passed(_d23, mix: MixEnum.Phoenix).Build();

        var summary = Write(player, Everybody(player),
            Enum.GetValues<Achievement2026>().ToDictionary(achievement => achievement, AsLongAsItGets),
            Enum.GetValues<Badge2026>().Select(badge => (badge, true)).ToArray()).Summary with
            {
                Rules = int.MaxValue, Type = Longest<PlayerType2026>(), BehindTheType = Longest<Badge2026>(),
                Year = Longest<KindOfYear2026>()
            };

        var column = typeof(RecapEntity).GetProperty(nameof(RecapEntity.Summary))!
            .GetCustomAttribute<MaxLengthAttribute>()!.Length;
        Assert.InRange(RecapJson.Write(summary).Length, 0, column);
    }

    private static T Longest<T>() where T : struct, Enum
    {
        return Enum.GetValues<T>().MaxBy(value => value.ToString().Length);
    }

    private Deed AsLongAsItGets(Achievement2026 achievement)
    {
        return new Deed
        {
            Chart = achievement is Achievement2026.DinnerForEight or Achievement2026.TheFullReportCard
                or Achievement2026.OneOfOne or Achievement2026.FullDiscography or Achievement2026.Completionist
                or Achievement2026.YouKnowPumpItUpDoesntDoLampsRight or Achievement2026.ClearlyHasFriends
                or Achievement2026.FriendshipIsMagic or Achievement2026.TitleHunter
                or Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs or Achievement2026.SpecialSnowflake
                or Achievement2026.GrandMashter or Achievement2026.NewShoes or Achievement2026.FullHouse
                or Achievement2026.NotOnMyWatch or Achievement2026.JustHoldOnToAllFighters
                ? null
                : _d23,
            Number = achievement is Achievement2026.DinnerForEight or Achievement2026.TheFullReportCard
                or Achievement2026.OneOfOne or Achievement2026.ACoolMillion or Achievement2026.OneSingleGreat
                or Achievement2026.TacoCat or Achievement2026.HowLowCanYouGo or Achievement2026.BigFeetOrInjuredBack
                or Achievement2026.Twinsies or Achievement2026.PerfectCouple or Achievement2026.NowYouCanPlayTheGame
                or Achievement2026.HandHolders or Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge
                or Achievement2026.OneSmallStep
                ? null
                : 9_999,
            Of = achievement is Achievement2026.WhatsEveryoneComplainingAbout
                or Achievement2026.TechnicallyNumberOneInTheWorld or Achievement2026.Completionist
                or Achievement2026.YouKnowPumpItUpDoesntDoLampsRight or Achievement2026.ClearlyHasFriends
                or Achievement2026.FriendshipIsMagic or Achievement2026.TitleHunter
                or Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs or Achievement2026.SpecialSnowflake
                or Achievement2026.GrandMashter
                ? 9_999
                : null,
            Score = achievement is Achievement2026.AnyDayNow or Achievement2026.TacoCat
                or Achievement2026.HowLowCanYouGo or Achievement2026.BigFeetOrInjuredBack or Achievement2026.Twinsies
                ? 999_999
                : null
        };
    }

    private static IEnumerable<string> WordsIn(JsonElement json)
    {
        return json.ValueKind switch
        {
            JsonValueKind.Object => json.EnumerateObject().SelectMany(p => WordsIn(p.Value)),
            JsonValueKind.Array => json.EnumerateArray().SelectMany(WordsIn),
            JsonValueKind.String => new[] { json.GetString()! },
            _ => Array.Empty<string>()
        };
    }
}
