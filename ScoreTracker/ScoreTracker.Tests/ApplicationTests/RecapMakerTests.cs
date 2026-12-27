using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RecapMakerTests
{
    private static readonly Chart Conflict = new ChartBuilder().WithSongName("Conflict").WithLevel(21).Build();

    private static RecapPlayer Playing(int plays)
    {
        return new RecapPlayerBuilder().From("Peru").Played(AMadeUpYear.Plays(plays, _ => Conflict).InSessionsOf(20)).Passed(Conflict).Build();
    }

    private static RecapPlayer WithOddDataFor(string stage)
    {
        var player = Playing(60);
        return stage switch
        {
            "the badges" => player with { Imports = null! },
            "what others are compared with" => player with { WorldBoards = null! },
            _ => player with { WorldPlaces = null! }
        };
    }

    [Theory]
    [Trait("Verifies", "DECK-007")]
    [InlineData("the badges")]
    [InlineData("what others are compared with")]
    [InlineData("the deck")]
    public void OnePlayersOddDataCostsNobodyElseTheirRecap(string stage)
    {
        var others = Enumerable.Range(0, 6).Select(_ => Playing(60)).ToArray();
        var odd = WithOddDataFor(stage);

        var (shared, recaps) = new EverybodyBuilder().With(others).With(odd).WorkedOut();

        Assert.False(recaps.ContainsKey(odd.Id));
        Assert.Equal(others.Select(player => player.Id).ToHashSet(), recaps.Keys.ToHashSet());
        Assert.All(recaps.Values, recap => Assert.NotNull(recap.Deck.Card));
        Assert.True(shared.Flags.IsRanked("Peru"));
    }

    [Theory]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    [InlineData(60, 1)]
    [InlineData(60, 2)]
    public void WhoeverNobodyCanBeComparedWithIsLeftOutAndTheLogSaysWhoItIs(int players, int odd)
    {
        var log = new Mock<ILogger<RecapMaker>>();
        var maker = new RecapMaker(log.Object);
        var people = new EverybodyBuilder().With(Enumerable.Range(0, players).Select(_ => Playing(3)).ToArray());
        var charts = new ChartsOfTheYear(people.WhatThereWas());
        var known = new KnownPlayers(people.Players.ToDictionary(player => player.Id, player => new KnownPlayer(maker.PartOf(player, charts),
                new RecapSummary(false), AMadeUpYear.InDecember, RulesOf2026.MadeBy, true)),
            people.Players.ToDictionary(player => player.Id, _ => (DateTimeOffset?)null));
        var theOdd = people.Players.Take(odd).Select(player => player.Id).ToArray();
        foreach (var player in theOdd)
        {
            var part = known.All[player].Part!;
            known.Put(new WorkedOut(player, part with { Year = part.Year! with { Finishes = null! } }, null, true), AMadeUpYear.InDecember);
        }

        var me = people.Players[^1];

        var (workedOut, shared) = maker.Make(new PlayersRead(people.WhatThereWas(), new Dictionary<Guid, PlayerScores> { [me.Id] = me.Scores }, [me]),
            known, AMadeUpYear.InDecember);

        var areEnoughLeft = odd * 50 <= players;
        Assert.Equal((areEnoughLeft, areEnoughLeft ? players - odd : null), (workedOut.Single(player => player.UserId == me.Id).Recap != null, shared?.Players));
        Assert.Equal(areEnoughLeft ? theOdd.ToHashSet() : [], workedOut.Where(player => player.Part == null).Select(player => player.UserId).ToHashSet());

        foreach (var player in workedOut) known.Put(player, AMadeUpYear.InDecember);
        maker.Make(new PlayersRead(people.WhatThereWas(), new Dictionary<Guid, PlayerScores> { [me.Id] = me.Scores }, [me]), known, AMadeUpYear.InDecember);

        Assert.Empty(known.WhoIsBehind());
        Assert.All(theOdd, player => Assert.Single(log.Invocations, call => call.Method.Name == nameof(ILogger.Log)
            && call.Arguments[2].ToString() == $"Comparing anybody with {player} failed"));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    public void ALackOfMemoryIsNobodysFault()
    {
        var (log, titles, shares) = (new Mock<ILogger<RecapMaker>>(), new Mock<IReadOnlyList<Name>>(), new Mock<IReadOnlyDictionary<Badge2026, Share>>());
        titles.Setup(all => all.GetEnumerator()).Throws<OutOfMemoryException>();
        shares.Setup(all => all[It.IsAny<Badge2026>()]).Throws<OutOfMemoryException>();
        var maker = new RecapMaker(log.Object);
        var people = new EverybodyBuilder().With(Playing(3), Playing(3));
        var (charts, me, other) = (new ChartsOfTheYear(people.WhatThereWas()), people.Players[0], people.Players[1]);
        var part = maker.PartOf(other, charts)!;
        part = part with { Year = part.Year! with { Shares = shares.Object } };
        var known = new KnownPlayers(new Dictionary<Guid, KnownPlayer> { [other.Id] = new(part, null, AMadeUpYear.InDecember, RulesOf2026.MadeBy, true) },
            new Dictionary<Guid, DateTimeOffset?> { [other.Id] = null });

        Assert.Throws<OutOfMemoryException>(() => maker.PartOf(me with { Titles = titles.Object }, charts));
        Assert.Throws<OutOfMemoryException>(() => maker.Make(new PlayersRead(people.WhatThereWas(),
            new Dictionary<Guid, PlayerScores> { [me.Id] = me.Scores }, [me]), known, AMadeUpYear.InDecember));

        Assert.Same(part, known.All[other.Id].Part);
        log.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "Y26-005")]
    public void HowManyShareATypeAndAKindOfYearIsCountedOverEverybodyAndASecondAccountOverEverybodyButTheFirst()
    {
        var first = Playing(60);
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id).Played(AMadeUpYear.Plays(60, i => AMadeUpYear.Charts(1, 9 + i % 9,
            ChartType.Double, $"Song {i}")[0]).InSessionsOf(20)).Build();
        var players = new[] { first, second, Playing(60), Playing(12) };

        var (shared, recaps) = new EverybodyBuilder().With(players).WorkedOut();

        Assert.Equal(3, shared.Players);
        Assert.Equal((2, 2), (recaps[first.Id].Deck.Type!.Players.Values.Sum(), recaps[second.Id].Deck.Type!.Players.Values.Sum()));
        Assert.Equal(2, recaps[first.Id].Deck.Type!.Players[recaps[first.Id].Summary.Type!.Value]);
        Assert.Equal(2, recaps[second.Id].Deck.Type!.Players[recaps[second.Id].Summary.Type!.Value]);
        Assert.Equal((3, 3), (recaps[first.Id].Deck.Year!.Players.Values.Sum(), recaps[second.Id].Deck.Year!.Players.Values.Sum()));
    }

    [Fact]
    [Trait("Verifies", "Y26-015")]
    public void NothingATypeRestsOnIsToldAgainOnTheCardOrBehindADoor()
    {
        Chart Song(string artist, int i) => new ChartBuilder().WithSongName($"{artist} {i}").WithArtist(artist).WithStepArtist("EXC").WithLevel(12 + i % 4).Build();
        var fan = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(60, i => i % 6 < 4 ? Song("Doin", i) : Song("BanYa", i)).InSessionsOf(6)).Build();
        var others = Enumerable.Range(0, 9).Select(player => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(60, i => i == player
            ? Song("Doin", i) : Song("BanYa", i)).InSessionsOf(20, AMadeUpYear.AMondayEvening.AddDays(20 + player))).Build()).ToArray();

        var deck = AMadeUpYear.DeckOf(fan, others);

        var behind = Assert.IsType<BadgeProof.FanClubPresident>(deck.Type!.Habits[0].Proof);
        Assert.Equal((PlayerType2026.Loyalist, "Doin"), (deck.Type.Type, behind.Artist));
        Assert.DoesNotContain(deck.Card!.Proofs, proof => proof is BadgeProof.FanClubPresident);
        Assert.Equal("BanYa", Assert.Single(deck.More!.Doors.OfType<MoreDoor.BlameAndThankThesePeople>()).SongArtist);
        Assert.DoesNotContain(deck.More.Doors, door => door is MoreDoor.MoreThanMost);
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "Y26BADGE-021")]
    public void AnArtistNobodyElseHasPlayedMakesNoNumberThatCannotBeSaved()
    {
        Chart Song(string artist, int i) => new ChartBuilder().WithSongName($"{artist} {i}").WithArtist(artist).WithLevel(12 + i % 4).Build();
        RecapPlayerBuilder Fan(string artist) => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(80, i => Song(artist, i % 40)).InSessionsOf(10));
        var first = Fan("BanYa").Build();
        var second = Fan("Somebody new").AsSecondAccountOf(first.Id).Build();

        var recap = new EverybodyBuilder().With(first, second).WorkedOut().Recaps[second.Id];

        Assert.DoesNotContain(Badge2026.FanClubPresident, recap.Summary.Badges);
        Assert.NotEmpty(RecapJson.Write(recap.Deck));
    }

    [Fact]
    [Trait("Verifies", "Y26-002")]
    [Trait("Verifies", "Y26-012")]
    public void TheWholeSetCountsTheTypeTheYearTheBadgesAndTheAchievements()
    {
        var (_, recaps) = new EverybodyBuilder().With(Playing(60), Playing(12)).With(new RecapPlayerBuilder()
            .Played(Conflict, AMadeUpYear.AMondayEvening, mix: MixEnum.Phoenix).Passed(Conflict, mix: MixEnum.Phoenix)).WorkedOut();

        Assert.Equal(2, recaps.Values.Count(recap => recap.Deck.TheWholeSet != null));
        Assert.All(recaps.Values.Where(recap => recap.Deck.TheWholeSet != null), recap => Assert.Equal(1
            + (recap.Summary.Type == null ? 0 : 1) + recap.Summary.Badges.Count + recap.Summary.Achievements.Count, recap.Deck.TheWholeSet!.Yours));
    }
}
